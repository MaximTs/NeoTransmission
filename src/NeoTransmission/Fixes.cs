using System;
using System.Windows.Forms;
using NeoTransmission.Localization;

namespace NeoTransmission
{
    public static class Fixes
    {
        public static void SetNotifyIconText(NotifyIcon ni, string text)
        {
            if (text.Length >= 128) throw new ArgumentOutOfRangeException(OtherStrings.NotifyIconLimitWarning);
            ni.Text = text;
        }
    }
}
