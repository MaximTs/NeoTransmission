using System;
using System.ComponentModel;
using System.Globalization;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms;

namespace NeoTransmission.CustomControls
{
    public partial class TorrentGeneralInfo : UserControl
    {
        public TorrentGeneralInfo()
        {
            InitializeComponent();
            SetStyle(ControlStyles.DoubleBuffer, true);
        }

        public void ApplyCulture(CultureInfo culture)
        {
            ComponentResourceManager resources = new ComponentResourceManager(GetType());
            ApplyCultureToLabels(Controls, resources, culture);
        }

        private void ApplyCultureToLabels(ControlCollection controls, ComponentResourceManager resources, CultureInfo culture)
        {
            foreach (Control control in controls)
            {
                if (control is Label)
                {
                    string text = resources.GetString(control.Name + ".Text", culture);
                    if (text != null)
                        control.Text = text;
                }
                if (control.HasChildren)
                    ApplyCultureToLabels(control.Controls, resources, culture);
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string TorrentName
        {
            get => torrentNameGroupBox.Text;
            set => torrentNameGroupBox.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string TimeElapsed
        {
            get => timeElapsedField.Text;
            set => timeElapsedField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Remaining
        {
            get => remainingField.Text;
            set => remainingField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string TimeLabelText
        {
            get => remainingLabel.Text;
            set => remainingLabel.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PiecesInfo
        {
            get => piecesInfoField.Text;
            set => piecesInfoField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Downloaded
        {
            get => downloadedField.Text;
            set => downloadedField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Uploaded
        {
            get => uploadedField.Text;
            set => uploadedField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Seeders
        {
            get => seedersField.Text;
            set => seedersField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string DownloadSpeed
        {
            get => downloadSpeedField.Text;
            set => downloadSpeedField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string UploadSpeed
        {
            get => uploadSpeedField.Text;
            set => uploadSpeedField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Leechers
        {
            get => leechersField.Text;
            set => leechersField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string DownloadLimit
        {
            get => downloadLimitField.Text;
            set => downloadLimitField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string UploadLimit
        {
            get => uploadLimitField.Text;
            set => uploadLimitField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Ratio
        {
            get => ratioField.Text;
            set => ratioField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Status
        {
            get => statusField.Text;
            set => statusField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string StartedAt
        {
            get => startedAtField.Text;
            set => startedAtField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string TorrentLocation
        {
            get => locationField.Text;
            set => locationField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string CreatedAt
        {
            get => createdAtField.Text;
            set => createdAtField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string TotalSize
        {
            get => totalSizeField.Text;
            set => totalSizeField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string CreatedBy
        {
            get => createdByField.Text;
            set => createdByField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Hash
        {
            get => hashField.Text;
            set => hashField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Error
        {
            get => errorField.Text;
            set => errorField.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ErrorVisible
        {
            get => errorLabel.Visible;
            set => errorLabel.Visible = errorField.Visible = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Comment
        {
            get => commentField.Text;
            set => commentField.Text = value;
        }

        public void BeginUpdate()
        {
            SetRedraw(0);
        }

        public void EndUpdate()
        {
            SetRedraw(1);
            Refresh();
        }

        [SuppressMessage("ReSharper", "InconsistentNaming")]
        private const Int32 WM_SETREDRAW = 0xB;
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
        private void SetRedraw(int param)
        {
            SendMessage(Handle, WM_SETREDRAW, new IntPtr(param), IntPtr.Zero);
        }
    }
}