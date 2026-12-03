[CmdletBinding()]
param(
    [Parameter(Mandatory)][PSCredential] $StandardCredential,
    [Parameter(Mandatory)][string] $PayloadRoot
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
$computer = Get-CimInstance Win32_ComputerSystem
if ($identity.Name.Split('\')[-1] -ne 'WireVantaAdmin' -or
    !$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator) -or
    $computer.Model -notmatch 'VirtualBox' -or $computer.PartOfDomain -or
    !(Get-NetIPAddress -IPAddress '192.168.77.10' -ErrorAction SilentlyContinue)) {
    throw 'Restricted policy requires the isolated WireVanta-Test guest and elevated WireVantaAdmin.'
}

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

public static class WireVantaAcceptanceLocalPolicy
{
    private static readonly string[] Profiles = { "DomainProfile", "PrivateProfile", "PublicProfile" };
    private const string Firewall = @"Software\Policies\Microsoft\WindowsFirewall\";
    private const string Setting = "AllowLocalPolicyMerge";
    private static Guid RegistryExtension = new Guid("35378EAC-683F-11D2-A89A-00C04FBBCFA2");
    private static Guid Editor = new Guid("0F6B957E-509E-11D1-A7CC-0000F87571E3");

    [ComImport, Guid("EA502723-A23D-11D1-A7D3-0000F87571E3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IGroupPolicyObject
    {
        void New([MarshalAs(UnmanagedType.LPWStr)] string domain, [MarshalAs(UnmanagedType.LPWStr)] string name, uint flags);
        void OpenDSGPO([MarshalAs(UnmanagedType.LPWStr)] string path, uint flags);
        void OpenLocalMachineGPO(uint flags);
        void OpenRemoteMachineGPO([MarshalAs(UnmanagedType.LPWStr)] string machine, uint flags);
        void Save([MarshalAs(UnmanagedType.Bool)] bool machine, [MarshalAs(UnmanagedType.Bool)] bool add, ref Guid extension, ref Guid editor);
        void Delete();
        void GetName(IntPtr buffer, int size);
        void GetDisplayName(IntPtr buffer, int size);
        void SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetPath(IntPtr buffer, int size);
        void GetDSPath(uint section, IntPtr buffer, int size);
        void GetFileSysPath(uint section, IntPtr buffer, int size);
        void GetRegistryKey(uint section, out IntPtr key);
    }

    public static int[] Read() { return UsePolicy(null); }

    public static void Write(int[] values)
    {
        if (values == null || values.Length != Profiles.Length)
            throw new ArgumentException("Provide all three profile merge values.");
        foreach (var value in values)
            if (value < -1 || value > 1) throw new ArgumentException("Only absent, disabled or enabled states are supported.");
        UsePolicy(values);
    }

    private static int[] UsePolicy(int[] values)
    {
        var type = Type.GetTypeFromCLSID(new Guid("EA502722-A23D-11D1-A7D3-0000F87571E3"), true);
        var policy = (IGroupPolicyObject)Activator.CreateInstance(type);
        try
        {
            policy.OpenLocalMachineGPO(1);
            IntPtr pointer;
            policy.GetRegistryKey(2, out pointer);
            var result = new int[Profiles.Length];
            using (var handle = new SafeRegistryHandle(pointer, true))
            using (var root = RegistryKey.FromHandle(handle))
            {
                for (var index = 0; index < Profiles.Length; index++)
                {
                    var path = Firewall + Profiles[index];
                    if (values == null)
                    {
                        using (var key = root.OpenSubKey(path))
                        {
                            var existing = key == null ? null : key.GetValue(Setting);
                            if (existing != null && !(existing is int))
                                throw new InvalidOperationException("Unexpected local firewall policy value type.");
                            result[index] = existing == null ? -1 : (int)existing;
                        }
                    }
                    else if (values[index] < 0)
                    {
                        using (var key = root.OpenSubKey(path, true))
                            if (key != null) key.DeleteValue(Setting, false);
                    }
                    else
                    {
                        using (var key = root.CreateSubKey(path)) key.SetValue(Setting, values[index], RegistryValueKind.DWord);
                    }
                }
            }
            if (values != null) policy.Save(true, true, ref RegistryExtension, ref Editor);
            return result;
        }
        finally { Marshal.FinalReleaseComObject(policy); }
    }
}
'@

function Read-EffectivePolicy {
    $fw = New-Object -ComObject HNetCfg.FwPolicy2
    try { return [int]$fw.LocalPolicyModifyState }
    finally { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($fw) }
}

function Refresh-ComputerPolicy {
    & gpupdate.exe /target:computer /force /wait:60 | Write-Host
    if ($LASTEXITCODE -ne 0) { throw "Windows Group Policy refresh exit=$LASTEXITCODE." }
}

$before = [WireVantaAcceptanceLocalPolicy]::Read()
if ((Read-EffectivePolicy) -ne 0 -or @($before | Where-Object { $_ -notin -1,1 }).Count -ne 0) {
    throw 'The local firewall policy is already restricted or has unexpected values.'
}
$persistedBefore = @(Get-NetFirewallRule -PolicyStore PersistentStore | Sort-Object Name | Select-Object Name,Enabled,Action)
$attempted = $false
try {
    $attempted = $true
    [WireVantaAcceptanceLocalPolicy]::Write([int[]]@(0,0,0))
    Refresh-ComputerPolicy
    if ((Read-EffectivePolicy) -ne 1 -or
        @(Get-NetFirewallProfile -PolicyStore ActiveStore | Where-Object { !$_.Enabled -or $_.AllowLocalFirewallRules -ne 'False' }).Count -gt 0) {
        throw 'The effective Windows firewall configuration did not reach the required GPO-restricted state.'
    }
    & (Join-Path $PSScriptRoot 'Run-Phase13Vm.ps1') -ConfirmVm WireVanta-Test -StandardUser WireVantaUser -StandardCredential $StandardCredential -Gpo Restricted -R8PayloadRoot $PayloadRoot -FollowUpCase Policy
    if ($LASTEXITCODE -ne 0) { throw "Restricted policy acceptance exit=$LASTEXITCODE." }
}
finally {
    if ($attempted) {
        [WireVantaAcceptanceLocalPolicy]::Write($before)
        Refresh-ComputerPolicy
        $after = [WireVantaAcceptanceLocalPolicy]::Read()
        $persistedAfter = @(Get-NetFirewallRule -PolicyStore PersistentStore | Sort-Object Name | Select-Object Name,Enabled,Action)
        $ruleChanges = Compare-Object $persistedBefore $persistedAfter -Property Name,Enabled,Action
        if (($before -join ',') -ne ($after -join ',') -or (Read-EffectivePolicy) -ne 0 -or $ruleChanges) {
            throw 'GPO cleanup failed independent Windows readback.'
        }
        'GPO cleanup PASS original merge values, policy state and persistent firewall rules restored.'
    }
}
