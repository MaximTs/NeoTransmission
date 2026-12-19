// transmission-remote-dotnet
// http://code.google.com/p/transmission-remote-dotnet/
// Copyright (C) 2009 Alan F
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <http://www.gnu.org/licenses/>.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using NeoTransmission.CustomControls;

namespace NeoTransmission.Forms
{
    partial class AboutDialog : CultureForm
    {
        readonly Dictionary<string, string> _coders = new Dictionary<string, string>
        {
            {"Alan F", "YWxhbkBldGgwLm9yZy51aw=="},
            {"András Első", "YW5kcmFzLmVsc29AZ21haWwuY29t"},
            {"Maxim.Ts", "TWF4aW0uVHNAbGl2ZS5ydQ=="}
        };
        public AboutDialog()
        {
            InitializeComponent();
            textBoxDescription.Text = " * IP Geolocation by DB-IP (https://db-ip.com), CC BY 4.0" + Environment.NewLine + textBoxDescription.Text;
            Version version = AssemblyVersion;
            Text = $"About {AssemblyTitle}";
            labelProductName.Text = AssemblyTitle;
            labelVersion.Text = $@"v{version.Major}.{version.Minor} ({"build"} {version.Build})";
            labelCopyright.Text = $"{AssemblyCopyright} {Encoding.ASCII.GetString(Convert.FromBase64String(""))}";
            tableLayoutPanel.ColumnStyles[0].Width = labelProductName.Width + 8;
            var hl = new LinkLabel.Link {Description = "desc"};
            hl.LinkData = hl.Name = "http://code.google.com/p/transmission-remote-dotnet";
            hl.Start = labelHomepageLink.Text.Length + 1;
            hl.Length = hl.Name.Length;
            labelHomepageLink.Text += " " + hl.Name;
            labelHomepageLink.Links.Add(hl);
            bool first = true;
            foreach (KeyValuePair<string, string> c in _coders)
            {
                var l = new LinkLabel.Link
                {
                    Description = "desc",
                    LinkData = Encoding.ASCII.GetString(Convert.FromBase64String(c.Value))
                };
                l.Name = $"{c.Key}";
                if (!first)
                    labelDevelopers.Text += ",";
                l.Start = labelDevelopers.Text.Length + 1;
                l.Length = l.Name.Length;
                labelDevelopers.Text += " " + l.Name;
                labelDevelopers.Links.Add(l);
                first = false;
            }
        }

        private void labelHomepageLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            labelHomepageLink.LinkVisited = true;
            
            Process.Start(new ProcessStartInfo(labelHomepageLink.Text.Substring(e.Link.Start, e.Link.Length)) { UseShellExecute = true });
        }

        private void labelCoders_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            try
            {
                e.Link.Visited = true;
                Process.Start(new ProcessStartInfo("mailto:" + e.Link.LinkData) { UseShellExecute = true });
            }
            catch (Exception)
            {
            }
        }

        #region Assembly Attribute Accessors

        public static string AssemblyTitle
        {
            get
            {
                object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyTitleAttribute), false);
                if (attributes.Length > 0)
                {
                    AssemblyTitleAttribute titleAttribute = (AssemblyTitleAttribute)attributes[0];
                    if (titleAttribute.Title != "")
                    {
                        return titleAttribute.Title;
                    }
                }
                return Path.GetFileNameWithoutExtension(Assembly.GetExecutingAssembly().Location);
            }
        }

        public static Version AssemblyVersion
        {
            get
            {
                return Assembly.GetExecutingAssembly().GetName().Version;
            }
        }

        public static string AssemblyDescription
        {
            get
            {
                object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyDescriptionAttribute), false);
                if (attributes.Length == 0)
                {
                    return "";
                }
                return ((AssemblyDescriptionAttribute)attributes[0]).Description;
            }
        }

        public static string AssemblyProduct
        {
            get
            {
                object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyProductAttribute), false);
                if (attributes.Length == 0)
                {
                    return "";
                }
                return ((AssemblyProductAttribute)attributes[0]).Product;
            }
        }

        public static string AssemblyCopyright
        {
            get
            {
                object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyCopyrightAttribute), false);
                if (attributes.Length == 0)
                {
                    return "";
                }
                return ((AssemblyCopyrightAttribute)attributes[0]).Copyright;
            }
        }

        public static string AssemblyCompany
        {
            get
            {
                object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyCompanyAttribute), false);
                if (attributes.Length == 0)
                {
                    return "";
                }
                return ((AssemblyCompanyAttribute)attributes[0]).Company;
            }
        }
        #endregion
    }
}
