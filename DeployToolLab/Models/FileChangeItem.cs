namespace DeployTool.Models;


public enum FileChangeStatus
{
    Added,
    Deleted,
    Modified,
    Identical
}

public enum DeployDecisionValue
{
    Pending,
    Apply,
    Skip,
    KeepProduction
}

public class FileChangeItem
{
    public string RelativePath { get; init; } = string.Empty;
    public string? ProductionFullPath { get; init; }
    public string? DeployFullPath { get; init; }
    public FileChangeStatus Status { get; set; }
    public DeployDecisionValue Decision { get; set; } = DeployDecisionValue.Pending;

    public long? ProductionSize { get; init; }
    public long? DeploySize { get; init; }
    public DateTime? ProductionLastModified { get; init; }
    public DateTime? DeployLastModified { get; init; }

    public string? ProductionFileVersion { get; init; }
    public string? DeployFileVersion { get; init; }
    public string? ProductionAssemblyVersion { get; init; }
    public string? DeployAssemblyVersion { get; init; }
    public bool IsDowngrade { get; init; }

    public bool IsBinary => Path.GetExtension(RelativePath).ToLowerInvariant()
        is ".dll" or ".exe" or ".pdb" or ".so" or ".dylib";

    public bool IsPdb => Path.GetExtension(RelativePath).Equals(".pdb", StringComparison.OrdinalIgnoreCase);

    public string? LinkedPdbPath { get; set; }

    // 양쪽에 있는 컴파일 산출물(dll/exe/pdb 등) — 같든 다르든 트리에 표시하지 않고 항상 덮어쓴다(Apply)
    public bool IsHiddenInTree { get; init; }

    // 스킵 규칙(DeployConfig.SkipPatterns)에 매칭된 경우 해당 패턴
    public string? SkipRule { get; set; }

    // When non-null, DeployExecutor writes this merged content instead of copying the deploy file
    public string? MergedJsonContent { get; set; }

    public string StatusIcon => Status switch
    {
        FileChangeStatus.Added => "🟢",
        FileChangeStatus.Deleted => "🔴",
        FileChangeStatus.Modified => "🟡",
        FileChangeStatus.Identical => "✅",
        _ => ""
    };
}
