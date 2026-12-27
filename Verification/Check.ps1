param([switch]$WithLocalDB)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$bin = Join-Path $root 'bin\Release'
Add-Type -Path (Join-Path $bin 'DVLD_DataAccess.dll')
Add-Type -Path (Join-Path $bin 'DVLD_Buisness.dll')

function Assert-Check($condition, $label) {
    if (!$condition) { throw "Failed: $label" }
    Write-Output "PASS $label"
}

foreach ($case in @(
    @('New',3,$false,$true),
    @('New',0,$false,$false),
    @('New',1,$false,$false),
    @('New',2,$false,$false),
    @('New',3,$true,$false),
    @('Cancelled',3,$false,$false),
    @('Completed',3,$false,$false)
)) {
    $actual = [DVLD_Buisness.clsLocalDrivingLicenseApplication]::CanIssueFirstLicense(
        $case[0], $case[1], $case[2])
    Assert-Check ($actual -eq $case[3]) "status=$($case[0]) passed=$($case[1]) active=$($case[2])"
}
if (!$WithLocalDB) { return }

# This script uses a new disposable LocalDB database, never the application backup.
$name = 'DVLD_Check_' + [guid]::NewGuid().ToString('N')
$server = 'Server=(localdb)\MSSQLLocalDB;Integrated Security=True;Pooling=False;'
$master = $server + 'Database=master'
$db = $server + "Database=$name"
function Invoke-CheckSql([string]$sql, [string]$target = $db) {
    $connection = [System.Data.SqlClient.SqlConnection]::new($target)
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = $sql
        $command.ExecuteScalar()
    } finally { $connection.Dispose() }
}
$previous = $env:DVLD_CONNECTION_STRING
Invoke-CheckSql "CREATE DATABASE [$name]" $master
try {
    $env:DVLD_CONNECTION_STRING = $db
    Invoke-CheckSql @'
CREATE TABLE Applications (ApplicationID int PRIMARY KEY, ApplicationStatus tinyint,
  ApplicantPersonID int, ApplicationTypeID int, LastStatusDate datetime,
  CONSTRAINT BlockCompletion CHECK (ApplicationStatus <> 3));
CREATE TABLE LocalDrivingLicenseApplications (LocalDrivingLicenseApplicationID int,
  ApplicationID int, LicenseClassID int);
CREATE TABLE TestAppointments (TestAppointmentID int, LocalDrivingLicenseApplicationID int, TestTypeID int);
CREATE TABLE Tests (TestAppointmentID int, TestResult bit);
CREATE TABLE Drivers (DriverID int IDENTITY PRIMARY KEY, PersonID int, CreatedByUserID int, CreatedDate datetime);
CREATE TABLE LicenseClasses (LicenseClassID int, DefaultValidityLength tinyint, ClassFees decimal(10,2));
CREATE TABLE Licenses (LicenseID int IDENTITY PRIMARY KEY, ApplicationID int, DriverID int,
  LicenseClass int, IssueDate datetime, ExpirationDate datetime, Notes nvarchar(max),
  PaidFees decimal(10,2), IsActive bit, IssueReason tinyint, CreatedByUserID int);
INSERT Applications VALUES (1,1,7,1,GETDATE());
INSERT LocalDrivingLicenseApplications VALUES (2,1,3);
INSERT LicenseClasses VALUES (3,10,25);
INSERT TestAppointments VALUES (1,2,1),(2,2,2),(3,2,2),(4,2,3);
INSERT Tests VALUES (1,1),(2,1),(3,1);
'@
    $app = [DVLD_Buisness.clsLocalDrivingLicenseApplication]::new()
    $app.ApplicationID = 1
    $app.LocalDrivingLicenseApplicationID = 2
    $app.ApplicantPersonID = 7
    $app.LicenseClassID = 3
    Assert-Check ($app.GetPassedTestCount() -eq 2) 'duplicate passes count once'
    Assert-Check ($app.IssueLicenseForTheFirstTime('',1) -eq -1) 'missing street test'
    Invoke-CheckSql 'INSERT Tests VALUES (4,1)'
    Assert-Check ($app.IssueLicenseForTheFirstTime('',1) -eq -1) 'forced status failure'
    Assert-Check ((Invoke-CheckSql 'SELECT (SELECT COUNT(*) FROM Drivers)+(SELECT COUNT(*) FROM Licenses)') -eq 0) 'rollback'
    Invoke-CheckSql 'ALTER TABLE Applications DROP CONSTRAINT BlockCompletion'
    Assert-Check ($app.IssueLicenseForTheFirstTime('test',1) -gt 0) 'successful issue'
    Assert-Check ((Invoke-CheckSql 'SELECT ApplicationStatus FROM Applications') -eq 3) 'completion'
    Assert-Check ($app.IssueLicenseForTheFirstTime('',1) -eq -1) 'repeat issue blocked'
    Assert-Check ((Invoke-CheckSql 'SELECT COUNT(*) FROM Licenses') -eq 1) 'single licence'
} finally {
    $env:DVLD_CONNECTION_STRING = $previous
    Invoke-CheckSql "DROP DATABASE [$name]" $master
}
