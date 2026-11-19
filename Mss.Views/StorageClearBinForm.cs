using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Mss.Views
{
    public partial class StorageClearBinForm : Form
    {
        public StorageClearBinForm(string location)
        {
            InitializeComponent();
            _lblMessage.Text = $"Are you sure you want to CLEAR Bin {location}?";
        }

        private void _BtnYes_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.OK;
        }

        private void _BtnNo_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
        }
    }
}
