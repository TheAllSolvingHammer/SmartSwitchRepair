namespace SmartSwitchRepair.TestData;

/// <summary>Made-up bug report text.</summary>
public static class SyntheticLog
{
    private const string OpenIndex =
        "01-01 10:00:01.000 10000 100 200 I [SSM]SdCardBackupCategoryInformation: "
        + "unzipCategoryInformation bkInfoFile is SmartSwitchBackup.backup\n";

    private const string JsonError =
        "android.util.MalformedJsonException: "
        + "Use JsonReader.setLenient(true) to accept malformed JSON at line 1 column 1234\n";

    public const string UnreadableIndex =
        "01-01 10:00:00.000 10000 100 200 I [SSM]SdCardContentManager: getSamsungCertificateKey success\n"
        + OpenIndex
        + "01-01 10:00:01.100 10000 100 200 W [SSM]JsonUtil: readJSONObject : exception - " + JsonError;

    public const string AccountProblem =
        "01-01 09:00:00.000 10000 100 200 I [SSM]SdCardContentManager: "
        + "getSamsungCertificateKey fail elapse: 40000 millisec\n";

    public const string Healthy =
        "01-01 09:59:00.000 10000 100 200 W [SSM]JsonUtil: another file - " + JsonError
        + OpenIndex
        + "01-01 10:00:02.000 10001 300 400 W OtherApp: " + JsonError;
}
