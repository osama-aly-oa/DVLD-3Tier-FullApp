<div align="center">

# DVLD

**Driving licence management for Windows**

C# &nbsp; · &nbsp; Windows Forms &nbsp; · &nbsp; .NET Framework 4.8 &nbsp; · &nbsp; ADO.NET &nbsp; · &nbsp; SQL Server

[![DVLD screen tour showing the application, test appointment and licence record](Project_Screenshots/DVLD_Preview.gif)](https://cdn.jsdelivr.net/gh/osama-aly-oa/DVLD-3Tier-FullApp@797a819c0b4c81b0dc378f65973c089b55d2784d/Project_Screenshots/DVLD_Screen_Tour.mp4)

[**Watch screen tour · 0:28**](https://cdn.jsdelivr.net/gh/osama-aly-oa/DVLD-3Tier-FullApp@797a819c0b4c81b0dc378f65973c089b55d2784d/Project_Screenshots/DVLD_Screen_Tour.mp4) &nbsp; / &nbsp; [Architecture](#architecture) &nbsp; / &nbsp; [Run locally](#run-locally) &nbsp; / &nbsp; [Checks](#checks)

</div>

A licensing clerk can open an application, schedule the next driving test and check whether a driver qualifies for a licence. DVLD also handles renewals, replacements, international licences and detention records.

[![The applications list shows which test can be scheduled for the selected request](Project_Screenshots/license-applications-list.png)](Project_Screenshots/license-applications-list.png)

## From application to licence

| Choose a licence class | Schedule a vision test | Inspect a licence |
|:---:|:---:|:---:|
| [![Local licence class selector](Project_Screenshots/new-license-application-tab.png)](Project_Screenshots/new-license-application-tab.png) | [![Test progress and appointments](Project_Screenshots/vision-test-appointments.png)](Project_Screenshots/vision-test-appointments.png) | [![Replacement licence and validity dates](Project_Screenshots/license-details.png)](Project_Screenshots/license-details.png) |

The [screen tour](https://cdn.jsdelivr.net/gh/osama-aly-oa/DVLD-3Tier-FullApp@797a819c0b4c81b0dc378f65973c089b55d2784d/Project_Screenshots/DVLD_Screen_Tour.mp4) uses four screenshots from the application. The last screen shows a separate replacement record.

## Architecture

| Project | Responsibility |
|---|---|
| [DVLD](DVLD.csproj) | Windows Forms screens for people, applications, appointments and licences |
| [DVLD_Buisness](DVLD_Buisness) | Application workflows and eligibility rules |
| [DVLD_DataAccess](DVLD_DataAccess) | Parameterised SQL commands and database transactions |

**What happens if the application changes while the form is open?** The [eligibility rule](DVLD_Buisness/clsLocalDrivingLicenseApplication.cs) requires a new request, a pass in each of the three required tests and no active licence in the same class. When the clerk clicks Issue, the [data layer](DVLD_DataAccess/FirstLicenseData.cs) reads the current records again inside a SQL transaction. Creating a driver if needed, issuing the licence and completing the application succeed or roll back together.

[Database diagram](DVLD_Database.png) · [All screenshots](Project_Screenshots)

## Run locally

Use Windows, Visual Studio 2022 with **.NET desktop development**, the .NET Framework 4.8 targeting pack and SQL Server.

1. Clone the project and open its root folder.

   ```powershell
   git clone https://github.com/osama-aly-oa/DVLD-3Tier-FullApp.git
   cd DVLD-3Tier-FullApp
   ```

2. In SQL Server Management Studio, restore [DVLD.bak](DVLD_DB/DVLD.bak) as **DVLD** on a development instance. Use a fresh database to avoid overwriting existing data.
3. The default connection uses Windows authentication on the local default instance. For another instance, set the environment variable before starting Visual Studio from the same shell.

   ```powershell
   $env:DVLD_CONNECTION_STRING = 'Server=.\SQLEXPRESS;Database=DVLD;Integrated Security=True;'
   Start-Process .\DVLD.sln
   ```

4. Set **DVLD** as the startup project, build the solution and press **F5**. Sign in with an active application account from your development database.

## Checks

From a Visual Studio Developer PowerShell window, build in Release mode and run the eligibility checks.

```powershell
msbuild DVLD.sln /t:Rebuild /p:Configuration=Release
powershell.exe -NoProfile -File .\Verification\Check.ps1
```

For database checks, install SQL Server Express LocalDB and run the following command in a fresh process.

```powershell
powershell.exe -NoProfile -File .\Verification\Check.ps1 -WithLocalDB
```

The [check script](Verification/Check.ps1) creates a temporary database with a small test schema and removes it afterwards. It covers duplicate test passes, rollback on a failed status update, successful issuance and repeat submissions. It does not exercise the Windows Forms UI or restore the full backup.
