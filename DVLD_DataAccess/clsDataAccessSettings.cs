using System;

namespace DVLD_DataAccess
{
    static class clsDataAccessSettings
    {
        public static readonly string ConnectionString =
            Environment.GetEnvironmentVariable("DVLD_CONNECTION_STRING")
            ?? "Server=.;Database=DVLD;Integrated Security=True;";
    }
}
