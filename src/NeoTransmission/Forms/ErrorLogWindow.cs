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
using System.Threading;
using System.Windows.Forms;
using NeoTransmission.Comparers;
using NeoTransmission.CustomControls;

namespace NeoTransmission.Forms
{
    public partial class ErrorLogWindow : CultureForm
    {
        private readonly ErrorsListViewColumnSorter _lvwColumnSorter;
        private int _lastlogitemscount;

        private SynchronizationContext _uiContext;

        private ErrorLogWindow()
        {
            InitializeComponent();
            errorListView.ListViewItemSorter = _lvwColumnSorter = new ErrorsListViewColumnSorter();
        }

        private void ErrorLogWindow_Load(object sender, EventArgs e)
        {
            _uiContext = SynchronizationContext.Current;
            Program.OnError += OnError;
            LoadLogItems();
        }

        private void closeButton_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void clearButton_Click(object sender, EventArgs e)
        {
            lock (errorListView)
            {
                errorListView.Items.Clear();
            }
            lock (Program.LogItems)
            {
                Program.LogItems.Clear();
            }
        }

        private void ErrorLogWindow_FormClosing(object sender, FormClosingEventArgs e)
        {
            Program.OnError -= OnError;
        }

        private void OnError(object sender, EventArgs e)
        {
            _uiContext.Post(_ => UpdateLogItems(), null);
        }

        private void UpdateLogItems()
        {
            if (IsDisposed || Disposing)
                return;

            errorListView.BeginUpdate();
            bool isDebugVisible = DebugCheckBox.Checked;
            lock (Program.LogItems)
            {
                lock (errorListView)
                {
                    List<LogListViewItem> logItems = Program.LogItems;
                    if (logItems.Count > _lastlogitemscount)
                    {
                        for (int i = _lastlogitemscount; i < logItems.Count; i++)
                        {
                            if (!logItems[i].Debug || isDebugVisible)
                                errorListView.Items.Add(CreateLogRow(logItems[i]));
                        }
                        _lastlogitemscount = Program.LogItems.Count;
                    }
                }
            }
            errorListView.Sort();
            Toolbox.StripeListView(errorListView);
            errorListView.EndUpdate();
        }

        private void errorListView_DoubleClick(object sender, EventArgs e)
        {
            lock (errorListView)
            {
                if (errorListView.SelectedItems.Count == 1)
                {
                    Clipboard.SetText(errorListView.SelectedItems[0].SubItems[2].Text);
                }
            }
        }

        private void errorListView_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            if (e.Column == _lvwColumnSorter.SortColumn)
            {
                _lvwColumnSorter.Order = (_lvwColumnSorter.Order == SortOrder.Ascending ? SortOrder.Descending : SortOrder.Ascending);
            }
            else
            {
                _lvwColumnSorter.SortColumn = e.Column;
                _lvwColumnSorter.Order = SortOrder.Ascending;
            }
            errorListView.Sort();
            Toolbox.StripeListView(errorListView);
        }

        private void DebugCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            errorListView.Items.Clear();
            LoadLogItems();
        }

        private void LoadLogItems()
        {
            errorListView.BeginUpdate();
            bool isDebugVisible = DebugCheckBox.Checked;
            lock (Program.LogItems)
            {
                lock (errorListView)
                {
                    foreach (LogListViewItem item in Program.LogItems)
                    {
                        if (!item.Debug || isDebugVisible)
                            errorListView.Items.Add(CreateLogRow(item));
                    }
                    _lastlogitemscount = Program.LogItems.Count;
                }
            }
            errorListView.Sort();
            Toolbox.StripeListView(errorListView);
            errorListView.EndUpdate();
        }

        private ListViewItem CreateLogRow(LogListViewItem item)
        {
            ListViewItem row = new ListViewItem(item.Text);
            for (int index = 1; index < item.SubItems.Count; index++)
                row.SubItems.Add(item.SubItems[index].Text);
            return row;
        }
    }
}
