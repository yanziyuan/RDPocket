using System.Drawing;
using System.Windows.Forms;

namespace FluentRDP.UI
{
    partial class FormRdpClient
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            panelRdp = new Panel();
            lbRdp = new Label();
            panelStartup = new Panel();
            flowConnections = new FlowLayoutPanel();
            panelActions = new Panel();
            btnConnect = new Button();
            btnSettings = new Button();
            btnNew = new Button();
            lblVersion = new Label();
            panelConnect = new Panel();
            btnCancel = new Button();
            lbConnecting = new Label();
            panelRdp.SuspendLayout();
            panelStartup.SuspendLayout();
            panelActions.SuspendLayout();
            panelConnect.SuspendLayout();
            SuspendLayout();
            // 
            // panelRdp
            // 
            panelRdp.Controls.Add(lbRdp);
            panelRdp.Dock = DockStyle.Fill;
            panelRdp.Location = new Point(0, 0);
            panelRdp.Name = "panelRdp";
            panelRdp.Size = new Size(964, 511);
            panelRdp.TabIndex = 0;
            // 
            // lbRdp
            // 
            lbRdp.Anchor = AnchorStyles.Bottom;
            lbRdp.Font = new Font("Segoe UI", 10F);
            lbRdp.Location = new Point(350, 227);
            lbRdp.Name = "lbRdp";
            lbRdp.Size = new Size(264, 80);
            lbRdp.TabIndex = 4;
            lbRdp.Text = "远程桌面客户端";
            lbRdp.TextAlign = ContentAlignment.MiddleCenter;
            lbRdp.Visible = false;
            // 
            // panelStartup
            // 
            panelStartup.BackColor = Color.FromArgb(250, 250, 252);
            panelStartup.Controls.Add(flowConnections);
            panelStartup.Controls.Add(panelActions);
            panelStartup.Dock = DockStyle.Fill;
            panelStartup.Location = new Point(0, 0);
            panelStartup.Name = "panelStartup";
            panelStartup.Size = new Size(964, 511);
            panelStartup.TabIndex = 1;
            //
            // flowConnections
            //
            flowConnections.AutoScroll = true;
            flowConnections.BackColor = Color.FromArgb(250, 250, 252);
            flowConnections.Dock = DockStyle.Fill;
            flowConnections.FlowDirection = FlowDirection.TopDown;
            flowConnections.Location = new Point(0, 0);
            flowConnections.Name = "flowConnections";
            flowConnections.Padding = new Padding(28, 28, 28, 20);
            flowConnections.Size = new Size(964, 439);
            flowConnections.TabIndex = 4;
            flowConnections.WrapContents = true;
            //
            // panelActions
            //
            panelActions.BackColor = Color.FromArgb(245, 246, 250);
            panelActions.Controls.Add(btnSettings);
            panelActions.Controls.Add(btnNew);
            panelActions.Controls.Add(btnConnect);
            panelActions.Controls.Add(lblVersion);
            panelActions.Dock = DockStyle.Bottom;
            panelActions.Location = new Point(0, 439);
            panelActions.Name = "panelActions";
            panelActions.Padding = new Padding(28, 12, 28, 12);
            panelActions.Size = new Size(964, 72);
            panelActions.TabIndex = 5;
            // 
            // btnConnect
            // 
            btnConnect.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnConnect.BackColor = Color.FromArgb(46, 105, 224);
            btnConnect.FlatAppearance.BorderSize = 0;
            btnConnect.FlatStyle = FlatStyle.Flat;
            btnConnect.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnConnect.ForeColor = Color.White;
            btnConnect.Location = new Point(676, 20);
            btnConnect.Name = "btnConnect";
            btnConnect.Size = new Size(130, 34);
            btnConnect.TabIndex = 1;
            btnConnect.Text = "连接";
            btnConnect.UseVisualStyleBackColor = false;
            btnConnect.Click += btnConnect_Click;
            //
            // btnNew
            //
            btnNew.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnNew.BackColor = Color.White;
            btnNew.FlatAppearance.BorderColor = Color.FromArgb(200, 206, 220);
            btnNew.FlatStyle = FlatStyle.Flat;
            btnNew.Font = new Font("Segoe UI", 11F);
            btnNew.ForeColor = Color.FromArgb(55, 65, 81);
            btnNew.Location = new Point(546, 20);
            btnNew.Name = "btnNew";
            btnNew.Size = new Size(110, 34);
            btnNew.TabIndex = 3;
            btnNew.Text = "新建";
            btnNew.UseVisualStyleBackColor = false;
            btnNew.Click += btnNew_Click;
            // 
            // btnSettings
            // 
            btnSettings.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSettings.BackColor = Color.White;
            btnSettings.FlatAppearance.BorderColor = Color.FromArgb(200, 206, 220);
            btnSettings.FlatStyle = FlatStyle.Flat;
            btnSettings.Font = new Font("Segoe UI", 11F);
            btnSettings.ForeColor = Color.FromArgb(55, 65, 81);
            btnSettings.Location = new Point(826, 20);
            btnSettings.Name = "btnSettings";
            btnSettings.Size = new Size(110, 34);
            btnSettings.TabIndex = 2;
            btnSettings.Text = "设置";
            btnSettings.UseVisualStyleBackColor = false;
            btnSettings.Click += btnSettings_Click;
            //
            // lblVersion
            //
            lblVersion.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblVersion.AutoSize = true;
            lblVersion.Font = new Font("Segoe UI", 9F);
            lblVersion.ForeColor = Color.FromArgb(140, 146, 160);
            lblVersion.Location = new Point(28, 27);
            lblVersion.Name = "lblVersion";
            lblVersion.TabIndex = 6;
            lblVersion.Text = "版本 1.1.1";
            // 
            // panelConnect
            // 
            panelConnect.Controls.Add(btnCancel);
            panelConnect.Controls.Add(lbConnecting);
            panelConnect.Dock = DockStyle.Fill;
            panelConnect.Location = new Point(0, 0);
            panelConnect.Name = "panelConnect";
            panelConnect.Size = new Size(964, 511);
            panelConnect.TabIndex = 1;
            panelConnect.Visible = false;
            // 
            // btnCancel
            // 
            btnCancel.Anchor = AnchorStyles.None;
            btnCancel.Font = new Font("Segoe UI", 14F);
            btnCancel.Location = new Point(382, 275);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(200, 50);
            btnCancel.TabIndex = 4;
            btnCancel.Text = "取消";
            btnCancel.UseVisualStyleBackColor = true;
            btnCancel.Visible = false;
            btnCancel.Click += btnCancel_Click;
            // 
            // lbConnecting
            // 
            lbConnecting.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            lbConnecting.Font = new Font("Segoe UI", 14.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            lbConnecting.Location = new Point(12, 208);
            lbConnecting.Name = "lbConnecting";
            lbConnecting.Size = new Size(940, 53);
            lbConnecting.TabIndex = 3;
            lbConnecting.Text = "正在连接...";
            lbConnecting.TextAlign = ContentAlignment.MiddleCenter;
            lbConnecting.Visible = false;
            // 
            // FormRdpClient
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(964, 511);
            Controls.Add(panelStartup);
            Controls.Add(panelConnect);
            Controls.Add(panelRdp);
            Name = "FormRdpClient";
            Text = "RDPocket";
            FormClosing += FormRdpClient_FormClosing;
            FormClosed += FormRdpClient_FormClosed;
            Shown += FormRdpClient_Shown;
            panelRdp.ResumeLayout(false);
            panelActions.ResumeLayout(false);
            panelActions.PerformLayout();
            panelStartup.ResumeLayout(false);
            panelStartup.PerformLayout();
            panelConnect.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Panel panelRdp;
        private Panel panelStartup;
        private FlowLayoutPanel flowConnections;
        private Panel panelActions;
        private Button btnConnect;
        private Button btnSettings;
        private Button btnNew;
        private Label lblVersion;
        private Panel panelConnect;
        private Label lbConnecting;
        private Label lbRdp;
        private Button btnCancel;
    }
}
