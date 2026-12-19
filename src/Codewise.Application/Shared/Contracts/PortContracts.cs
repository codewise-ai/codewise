namespace Codewise.Application.Shared.Contracts;

public sealed record ProjectFileContent(string Content, string Sha256, bool IsTruncated);

public sealed record ProjectSourceFile(string Content, string Sha256);
