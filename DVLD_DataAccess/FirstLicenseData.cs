using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;

namespace DVLD_DataAccess
{
    public static class FirstLicenseData
    {
        // Lock the current application and read eligibility inside the same transaction as the writes.
        private const string ReadEligibility = @"
SELECT a.ApplicationStatus,
       (SELECT COUNT(DISTINCT ap.TestTypeID)
        FROM TestAppointments ap JOIN Tests t ON t.TestAppointmentID = ap.TestAppointmentID
        WHERE ap.LocalDrivingLicenseApplicationID = l.LocalDrivingLicenseApplicationID
          AND ap.TestTypeID IN (1,2,3) AND t.TestResult = 1),
       CASE WHEN EXISTS (
           SELECT 1 FROM Drivers d JOIN Licenses x ON x.DriverID = d.DriverID
           WHERE d.PersonID = a.ApplicantPersonID AND x.LicenseClass = l.LicenseClassID
             AND x.IsActive = 1) THEN 1 ELSE 0 END
FROM Applications a WITH (UPDLOCK)
JOIN LocalDrivingLicenseApplications l ON l.ApplicationID = a.ApplicationID
WHERE l.LocalDrivingLicenseApplicationID = @localId AND a.ApplicationID = @id
  AND a.ApplicantPersonID = @person AND l.LicenseClassID = @class AND a.ApplicationTypeID = 1;";

        private const string WriteLicense = @"
SET NOCOUNT ON;
DECLARE @now datetime = GETDATE(), @driver int, @license int;
SELECT @driver = DriverID FROM Drivers WITH (UPDLOCK) WHERE PersonID = @person;
IF @driver IS NULL
BEGIN
    INSERT INTO Drivers (PersonID, CreatedByUserID, CreatedDate) VALUES (@person, @user, @now);
    SET @driver = SCOPE_IDENTITY();
END;
INSERT INTO Licenses (ApplicationID, DriverID, LicenseClass, IssueDate, ExpirationDate,
                      Notes, PaidFees, IsActive, IssueReason, CreatedByUserID)
SELECT @id, @driver, @class, @now, DATEADD(year, DefaultValidityLength, @now),
       @notes, ClassFees, 1, 1, @user
FROM LicenseClasses WHERE LicenseClassID = @class;
IF @@ROWCOUNT <> 1 RETURN;
SET @license = SCOPE_IDENTITY();
UPDATE Applications SET ApplicationStatus = 3, LastStatusDate = @now
WHERE ApplicationID = @id AND ApplicationStatus = 1;
IF @@ROWCOUNT = 1 SELECT @license;";

        public static int Issue(int localId, int applicationId, int personId, int classId,
            string notes, int userId, Func<int, int, bool, bool> canIssue)
        {
            try
            {
                using (var connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
                {
                    connection.Open();
                    using (var tx = connection.BeginTransaction(IsolationLevel.Serializable))
                    using (var cmd = new SqlCommand(ReadEligibility, connection, tx))
                    {
                        cmd.Parameters.Add("@localId", SqlDbType.Int).Value = localId;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = applicationId;
                        cmd.Parameters.Add("@person", SqlDbType.Int).Value = personId;
                        cmd.Parameters.Add("@class", SqlDbType.Int).Value = classId;
                        using (var row = cmd.ExecuteReader())
                        {
                            if (!row.Read() || !canIssue(Convert.ToInt32(row[0]), row.GetInt32(1),
                                row.GetInt32(2) == 1)) return -1;
                        }

                        cmd.CommandText = WriteLicense;
                        cmd.Parameters.Add("@notes", SqlDbType.NVarChar, -1).Value = notes ?? "";
                        cmd.Parameters.Add("@user", SqlDbType.Int).Value = userId;
                        object result = cmd.ExecuteScalar();
                        // Disposing an uncommitted transaction rolls back all three writes.
                        if (!(result is int) || (int)result <= 0) return -1;
                        tx.Commit();
                        return (int)result;
                    }
                }
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException ||
                                       ex is ArgumentException)
            {
                Trace.TraceError("First licence issue failed for application {0}: {1}",
                    applicationId, ex.GetType().Name);
                return -1;
            }
        }
    }
}
