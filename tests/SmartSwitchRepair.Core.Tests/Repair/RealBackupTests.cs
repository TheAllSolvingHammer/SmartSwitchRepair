using System.Security.Cryptography;
using SmartSwitchRepair.Core.Repair;
using Xunit;

namespace SmartSwitchRepair.Core.Tests.Repair;

/// <summary>Repairs a private real backup when its folder is set.</summary>
public sealed class RealBackupTests
{
    private const string FolderVariable = "SSREPAIR_CASE_DIR";
    private const string ExpectedHash = "eab6defe40aea8dbf14f487ffdd948d2386ff00b7aa6377b08a94f0677ab5dd2";

    [Fact]
    public async Task The_real_backup_gives_the_agreed_result()
    {
        var folder = Environment.GetEnvironmentVariable(FolderVariable);
        Assert.SkipWhen(string.IsNullOrEmpty(folder), $"{FolderVariable} is not set.");

        var output = Directory.CreateTempSubdirectory("ssrepair-real-").FullName;

        try
        {
            var path = Path.Combine(output, "SmartSwitchBackup.enc");
            var result = await new FileRepairer(new IndexRepairer()).RepairAsync(
                Path.Combine(folder!, "SmartSwitchBackup.enc"),
                Path.Combine(folder!, "SmartSwitchBackup.backup"),
                path,
                TestContext.Current.CancellationToken);

            Assert.Equal(FileRepairStatus.Written, result.Status);
            Assert.Equal(ExpectedHash, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))));
        }
        finally
        {
            Directory.Delete(output, recursive: true);
        }
    }
}
