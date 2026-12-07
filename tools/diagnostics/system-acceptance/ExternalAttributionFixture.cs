using WireVanta.Contracts.V1;

namespace WireVanta.Acceptance;

internal static partial class Program
{
    private static int ExternalAttributionFixture(TextWriter output)
    {
        static Observation Frame(long time, long poll, params (int Pid, int Bytes)[] rows)
        {
            var frame = new TelemetrySnapshot { ObservedUtcMs = time, AttributionStatus = "ready" };
            foreach (var (pid, bytes) in rows)
                frame.Applications.Add(new ApplicationSnapshot { ProcessId = pid, Name = ImageName, UploadBytes = $"{bytes}", DownloadBytes = $"{bytes}" });
            return new(frame, time + 1, poll);
        }

        var tcp = new SenderEvidence("TCP4", new(41, 100), new(1001, 1010, TcpBytes));
        var udp = new SenderEvidence("UDP4", new(42, 101), new(4801, 4810, DatagramBytes * Datagrams));
        var service = new Generation(10, 55);
        var baseline = Frame(1000, 0).Frame;
        var early = Frame(2000, 200, (tcp.Process.Pid, TcpBytes));
        var late = Frame(5000, 400, (tcp.Process.Pid, TcpBytes), (udp.Process.Pid, DatagramBytes * Datagrams));
        var changedImage = Frame(3000, 400, (tcp.Process.Pid, TcpBytes));
        changedImage.Frame.Applications[0].Name = "foreign";
        var loss = Frame(2000, 200, (tcp.Process.Pid, TcpBytes));
        loss.Frame.QueueLostEvents = 1;
        var cases = new (string Label, bool Pass)[]
        {
            ("TCP in its original time window", EvaluateExternalSender(tcp, [early]).Correct),
            ("late TCP and UDP in one snapshot on separate PIDs", EvaluateExternalSender(tcp, [late]).Correct && EvaluateExternalSender(udp, [late]).Correct),
            ("TCP beyond the next publication tick is rejected", !EvaluateExternalSender(tcp, [Frame(5511, 400, (tcp.Process.Pid, TcpBytes))]).Correct),
            ("serial TCP/UDP sharing a PID is ambiguous", !DistinctSenders([tcp, udp with { Process = tcp.Process }])),
            ("PID reuse with a different creation identity is ambiguous", !DistinctSenders([tcp, udp with { Process = tcp.Process with { CreationUtcTicks = 102 } }])),
            ("separate live process generations", DistinctSenders([tcp, udp])),
            ("wrong PID cannot substitute for missing TCP", !EvaluateExternalSender(tcp, [Frame(3000, 300, (42, TcpBytes))]).Correct),
            ("wrong process image is rejected", !EvaluateExternalSender(tcp, [changedImage]).Correct),
            ("missing events are rejected", !EvaluateExternalSender(tcp, [Frame(3000, 300)]).Correct),
            ("duplicate bytes on distinct frames are rejected", !EvaluateExternalSender(tcp, [early, late]).Correct),
            ("repeated IPC reads of a snapshot count once", EvaluateExternalSender(tcp, [early, early]).Correct),
            ("service PID reuse changes the generation", ValidateExternalWindow(service, service with { CreationUtcTicks = 56 }, baseline, [early]) == "service-generation-changed"),
            ("delayed IPC response may still fit the polling budget", ValidateExternalWindow(service, service, baseline, [early, late with { PollMs = 1199 }]) is null),
            ("a full publication period between reads is rejected", ValidateExternalWindow(service, service, baseline, [early, late with { PollMs = 1200 }]) == "polling-gap"),
            ("conflicting views of the same snapshot are rejected", ValidateExternalWindow(service, service, baseline, [early, Frame(2000, 300)]) == "conflicting-snapshot"),
            ("loss cannot be masked by matching bytes", ValidateExternalWindow(service, service, baseline, [loss]) == "attribution-or-loss"),
            ("a snapshot before socket completion is insufficient", !EvaluateExternalSender(tcp with { Socket = tcp.Socket with { EndUtcMs = 5100 } }, [late]).Correct)
        };
        foreach (var (label, pass) in cases) output.WriteLine($"{(pass ? "PASS" : "FAIL")} {label}");
        output.WriteLine("Contract limitation: application snapshots contain PID and bytes, with no protocol or individual accepted event identity.");
        return cases.All(row => row.Pass) ? 0 : 1;
    }
}
