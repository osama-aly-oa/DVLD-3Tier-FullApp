using DVLD.Classes;
using DVLD_Buisness;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DVLD.DriverLicense
{
    public partial class frmIssueDriverLicenseFirstTime : Form
    {
        private int _LocalDrivingLicenseApplicationID;
        private  clsLocalDrivingLicenseApplication _LocalDrivingLicenseApplication;

        public frmIssueDriverLicenseFirstTime(int LocalDrivingLicenseApplicationID)
        {
            InitializeComponent();
            _LocalDrivingLicenseApplicationID = LocalDrivingLicenseApplicationID;
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();

        }

        private void frmIssueDriverLicenseFirstTime_Load(object sender, EventArgs e)
        {

            txtNotes.Focus();            
            _LocalDrivingLicenseApplication = clsLocalDrivingLicenseApplication.FindByLocalDrivingAppLicenseID(_LocalDrivingLicenseApplicationID);

            if (_LocalDrivingLicenseApplication ==null)
            {

                MessageBox.Show("No Applicaiton with ID=" + _LocalDrivingLicenseApplicationID.ToString(), "Not Allowed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
                return;
            }


            if (!clsLocalDrivingLicenseApplication.CanIssueFirstLicense(
                _LocalDrivingLicenseApplication.ApplicationStatus,
                _LocalDrivingLicenseApplication.GetPassedTestCount(),
                _LocalDrivingLicenseApplication.IsLicenseIssued()))
            {
                MessageBox.Show("Issuing a license requires a new application, three passed tests and no active license for this class.",
                    "Not allowed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
                return;
            }

            ctrlDrivingLicenseApplicationInfo1.LoadApplicationInfoByLocalDrivingAppID(_LocalDrivingLicenseApplicationID);
          


        }

        private void btnIssueLicense_Click(object sender, EventArgs e)
        {
            int LicenseID=  _LocalDrivingLicenseApplication.IssueLicenseForTheFirstTime(txtNotes.Text.Trim(),clsGlobal.CurrentUser.UserID);

            if (LicenseID != -1)
            {
                MessageBox.Show("License Issued Successfully with License ID = " + LicenseID.ToString(),
                    "Succeeded",MessageBoxButtons.OK, MessageBoxIcon.Information);

                this.Close();
            }
              else
            {
                MessageBox.Show("Could not issue the license. Refresh the application and check the test results and license status." ,
                 "Issue failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }
    }
}
