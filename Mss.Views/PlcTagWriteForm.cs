using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using DacQuest.DFX.Core.Configuration;
using DacQuest.DFX.Core.DataItems;
using DacQuest.DFX.Core.MessageBox;
using DacQuest.DFX.Core.Messaging;
using Mss.Collections;
using Mss.Common;

namespace Mss.Views
{
    public partial class PlcTagWriteForm : Form
    {
        PlcTagItem _plcTagItem;
        PlcTagsProxy _plcTagsProxy;

        public PlcTagWriteForm(
            PlcTagItem plcTagItem,
            PlcTagsProxy proxy)
        {
            InitializeComponent();
            _plcTagItem = plcTagItem;
            _plcTagsProxy = proxy;
            Text = $"Write Tag: {plcTagItem.TagName}";
            if (plcTagItem.DataType != XValueDataType.String)
            {
                // Only a String tag can be cleared, so hide the check box and close the gap.
                int shift = _btnWriteTag.Top - _chkWriteEmptyString.Top;
                _chkWriteEmptyString.Visible = false;
                _btnWriteTag.Top -= shift;
                _btnCancel.Top -= shift;
                ClientSize = new Size(ClientSize.Width, ClientSize.Height - shift);
            }
        }

        private void _TxtNewTagValue_TextChanged(object sender, EventArgs e)
        {

        }

        private void _ChkWriteEmptyString_CheckedChanged(object sender, EventArgs e)
        {
            if (_chkWriteEmptyString.Checked)
            {
                _txtNewTagValue.Text = string.Empty;
            }
            _txtNewTagValue.Enabled = !_chkWriteEmptyString.Checked;
        }

        private void _BtnWriteTag_Click(object sender, EventArgs e)
        {
            bool isString = _plcTagItem.DataType == XValueDataType.String;
            bool writeEmptyString = isString && _chkWriteEmptyString.Checked;
            string text = writeEmptyString ? string.Empty : _txtNewTagValue.Text;
            if (!writeEmptyString && !_IsValueAccepted(text, isString))
            {
                return;
            }
            PlcTagItem workingTag = XDataItem.Clone(_plcTagItem);
            switch (_plcTagItem.DataType)
            {
                case XValueDataType.Boolean:
                    if (text == "0")
                    {
                        text = "False";
                    }
                    else if (text == "1")
                    {
                        text = "True";
                    }
                    if (text != "True" && text != "False")
                    {
                        MessageBox.Show(
                            this,
                            $"The new value is not valid for Tag '{_plcTagItem.TagName}' which is of type '{_plcTagItem.DataTypeText}'.",
                            "Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                        return;
                    }
                    workingTag.NewBooleanValue = bool.Parse(text);
                    break;
                case XValueDataType.Int16:
                    if (!short.TryParse(text, out short shortValue))
                    {
                        MessageBox.Show(
                            this,
                            $"The new value is not valid for Tag '{_plcTagItem.TagName}' which is of type '{_plcTagItem.DataTypeText}'.",
                            "Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                        return;
                    }
                    workingTag.NewInt16Value = shortValue;
                    break;
                case XValueDataType.Int32:
                    if (!int.TryParse(text, out int intValue))
                    {
                        MessageBox.Show(
                            this,
                            $"The new value is not valid for Tag '{_plcTagItem.TagName}' which is of type '{_plcTagItem.DataTypeText}'.",
                            "Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                        return;
                    }
                    workingTag.NewInt32Value = intValue;
                    break;
                case XValueDataType.String:
                    workingTag.NewStringValue = text;
                    break;
                default:
                    return;
            }
            workingTag.WriteTag = true;
            try
            {
                UseWaitCursor = true;
                if (!_IsPlcTagServiceRunning())
                {
                    UseWaitCursor = false;
                    XMessageBox.Show(
                        this,
                        "The PLC Tag Service is not running, so the tag was not written. Start the service and try again.",
                        "Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }
                if (!_plcTagsProxy.SafeUpdate(_plcTagItem.TagName, _plcTagItem, ref workingTag))
                {
                    UseWaitCursor = false;
                    XMessageBox.Show(
                        this,
                        "Update Failed. PLC Data was Stale.",
                        "Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }
                DialogResult = DialogResult.OK;
            }
            finally
            {
                UseWaitCursor = false;
            }
        }

        // An empty or whitespace-only value is refused (an empty string is written only through
        // the check box), and a String value with leading or trailing whitespace needs the
        // user's confirmation, so neither is written by accident.
        private bool _IsValueAccepted(string text, bool isString)
        {
            PlcStringValueKind kind = PlcStringValue.Classify(text);
            if (kind == PlcStringValueKind.Empty || kind == PlcStringValueKind.WhitespaceOnly)
            {
                XMessageBox.Show(
                    this,
                    isString
                        ? "Enter a value that isn't only spaces, or check 'Write an empty string' to clear the tag."
                        : "Enter a value.",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return false;
            }
            return !isString
                || kind != PlcStringValueKind.PaddedWithWhitespace
                || XMessageBox.Show(
                    this,
                    $"The value for Tag '{_plcTagItem.TagName}' starts or ends with spaces:{Environment.NewLine}{Environment.NewLine}[{text}]{Environment.NewLine}{Environment.NewLine}Write it exactly as typed?",
                    "Confirm Write",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        private bool _IsPlcTagServiceRunning()
        {
            return XMessaging.SyncPublish(
                out XStringMessageData _,
                Constant.PlcTagServicePingTimeoutMilliseconds,
                Constant.PlcTagServicePingMessageTopicName,
                new XStringMessageData(_plcTagItem.TagName),
                XMessageScopes.All,
                this);
        }

    }
}
