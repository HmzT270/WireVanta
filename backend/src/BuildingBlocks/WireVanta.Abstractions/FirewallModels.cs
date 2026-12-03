namespace WireVanta.Abstractions;

public sealed record FirewallRuleInfo(Guid Id, string Name, bool Enabled);
public sealed record FirewallOverview(string Status, bool CanModify, IReadOnlyList<FirewallRuleInfo> Rules);
public sealed record FirewallTarget(Guid Id, string Path, bool OriginallyEnabled, bool Exists);
public sealed record FirewallApplication(int ProcessId, string Name, long CreatedFileTime);

public sealed record FirewallAuditRecord(string OperationId, string RequesterSid, string ApproverSid, uint SessionId,
    Guid Target, bool RequestedEnabled, bool OriginalEnabled, bool OriginalExists, long CreatedUtcMs, string Outcome);
public sealed record SecurityObservation(string Kind, string Label, long ObservedUtcMs);

public interface IFirewallOperations
{
    FirewallOverview Read();
    FirewallApplication? ReadApplication(int processId, out string result);
    FirewallTarget ResolveTarget(int processId, Guid ruleId, long createdFileTime = 0, string callerImage = "");
    bool Verify(Guid ruleId, bool expectedEnabled, bool expectedExists);
}

public interface IFirewallAuditStore
{
    Task RecordClaimAsync(FirewallAuditRecord record, CancellationToken cancellationToken);
    Task<FirewallAuditRecord?> FindAsync(string operationId, CancellationToken cancellationToken);
    Task<bool> KnowsTargetAsync(Guid ruleId, CancellationToken cancellationToken);
    Task<bool> CompleteAsync(string operationId, string result, CancellationToken cancellationToken);
    Task<IReadOnlyList<SecurityObservation>> ReadObservationsAsync(string sid, long since, CancellationToken cancellationToken);
}
