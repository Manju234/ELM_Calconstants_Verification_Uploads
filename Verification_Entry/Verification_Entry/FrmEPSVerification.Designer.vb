<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class FrmProductionAutoEntry
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.rbScan = New System.Windows.Forms.RadioButton()
        Me.rbManual = New System.Windows.Forms.RadioButton()
        Me.lblDespSlno = New System.Windows.Forms.Label()
        Me.txtDespSlno = New System.Windows.Forms.TextBox()
        Me.btnAdd = New System.Windows.Forms.Button()
        Me.dgvMeters = New System.Windows.Forms.DataGridView()
        Me.btnProcess = New System.Windows.Forms.Button()
        Me.btnRemove = New System.Windows.Forms.Button()
        Me.btnClear = New System.Windows.Forms.Button()
        Me.btnExit = New System.Windows.Forms.Button()
        Me.lblTotal = New System.Windows.Forms.Label()
        Me.lblStatus = New System.Windows.Forms.Label()
        Me.lblExcelFile = New System.Windows.Forms.Label()
        Me.txtExcelpath = New System.Windows.Forms.TextBox()
        Me.btnBrowseExcel = New System.Windows.Forms.Button()
        Me.lblExcelStatus = New System.Windows.Forms.Label()
        Me.btnAssignSamples = New System.Windows.Forms.Button()
        Me.dgvPreview = New System.Windows.Forms.DataGridView()
        CType(Me.dgvMeters, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvPreview, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'lblTitle
        '
        Me.lblTitle.AutoSize = True
        Me.lblTitle.Location = New System.Drawing.Point(328, 20)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Size = New System.Drawing.Size(80, 13)
        Me.lblTitle.TabIndex = 0
        Me.lblTitle.Text = "Auto Entry EPS"
        '
        'rbScan
        '
        Me.rbScan.AutoSize = True
        Me.rbScan.Checked = True
        Me.rbScan.Location = New System.Drawing.Point(115, 64)
        Me.rbScan.Name = "rbScan"
        Me.rbScan.Size = New System.Drawing.Size(93, 17)
        Me.rbScan.TabIndex = 1
        Me.rbScan.TabStop = True
        Me.rbScan.Text = "Barcode Scan"
        Me.rbScan.UseVisualStyleBackColor = True
        '
        'rbManual
        '
        Me.rbManual.AutoSize = True
        Me.rbManual.Location = New System.Drawing.Point(241, 64)
        Me.rbManual.Name = "rbManual"
        Me.rbManual.Size = New System.Drawing.Size(87, 17)
        Me.rbManual.TabIndex = 2
        Me.rbManual.TabStop = True
        Me.rbManual.Text = "Manual Entry"
        Me.rbManual.UseVisualStyleBackColor = True
        '
        'lblDespSlno
        '
        Me.lblDespSlno.AutoSize = True
        Me.lblDespSlno.Location = New System.Drawing.Point(115, 112)
        Me.lblDespSlno.Name = "lblDespSlno"
        Me.lblDespSlno.Size = New System.Drawing.Size(118, 13)
        Me.lblDespSlno.TabIndex = 3
        Me.lblDespSlno.Text = "Dispatch Serial Number"
        '
        'txtDespSlno
        '
        Me.txtDespSlno.Location = New System.Drawing.Point(115, 137)
        Me.txtDespSlno.Name = "txtDespSlno"
        Me.txtDespSlno.Size = New System.Drawing.Size(136, 20)
        Me.txtDespSlno.TabIndex = 4
        '
        'btnAdd
        '
        Me.btnAdd.Location = New System.Drawing.Point(480, 134)
        Me.btnAdd.Name = "btnAdd"
        Me.btnAdd.Size = New System.Drawing.Size(75, 23)
        Me.btnAdd.TabIndex = 5
        Me.btnAdd.Text = "Add Meter"
        Me.btnAdd.UseVisualStyleBackColor = True
        '
        'dgvMeters
        '
        Me.dgvMeters.AllowUserToAddRows = False
        Me.dgvMeters.AllowUserToDeleteRows = False
        Me.dgvMeters.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill
        Me.dgvMeters.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.dgvMeters.Location = New System.Drawing.Point(118, 188)
        Me.dgvMeters.Name = "dgvMeters"
        Me.dgvMeters.ReadOnly = True
        Me.dgvMeters.RowHeadersVisible = False
        Me.dgvMeters.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
        Me.dgvMeters.Size = New System.Drawing.Size(505, 150)
        Me.dgvMeters.TabIndex = 6
        '
        'btnProcess
        '
        Me.btnProcess.Location = New System.Drawing.Point(221, 383)
        Me.btnProcess.Name = "btnProcess"
        Me.btnProcess.Size = New System.Drawing.Size(75, 23)
        Me.btnProcess.TabIndex = 7
        Me.btnProcess.Text = "Process All"
        Me.btnProcess.UseVisualStyleBackColor = True
        '
        'btnRemove
        '
        Me.btnRemove.Location = New System.Drawing.Point(118, 427)
        Me.btnRemove.Name = "btnRemove"
        Me.btnRemove.Size = New System.Drawing.Size(90, 23)
        Me.btnRemove.TabIndex = 8
        Me.btnRemove.Text = "Remove selected No"
        Me.btnRemove.UseVisualStyleBackColor = True
        '
        'btnClear
        '
        Me.btnClear.Location = New System.Drawing.Point(221, 427)
        Me.btnClear.Name = "btnClear"
        Me.btnClear.Size = New System.Drawing.Size(75, 23)
        Me.btnClear.TabIndex = 9
        Me.btnClear.Text = "Clear ALL"
        Me.btnClear.UseVisualStyleBackColor = True
        '
        'btnExit
        '
        Me.btnExit.Location = New System.Drawing.Point(616, 383)
        Me.btnExit.Name = "btnExit"
        Me.btnExit.Size = New System.Drawing.Size(75, 23)
        Me.btnExit.TabIndex = 10
        Me.btnExit.Text = "EXIT"
        Me.btnExit.UseVisualStyleBackColor = True
        '
        'lblTotal
        '
        Me.lblTotal.AutoSize = True
        Me.lblTotal.Location = New System.Drawing.Point(115, 351)
        Me.lblTotal.Name = "lblTotal"
        Me.lblTotal.Size = New System.Drawing.Size(81, 13)
        Me.lblTotal.TabIndex = 11
        Me.lblTotal.Text = "Total Meters : 0"
        '
        'lblStatus
        '
        Me.lblStatus.AutoSize = True
        Me.lblStatus.Location = New System.Drawing.Point(533, 351)
        Me.lblStatus.Name = "lblStatus"
        Me.lblStatus.Size = New System.Drawing.Size(38, 13)
        Me.lblStatus.TabIndex = 12
        Me.lblStatus.Text = "Ready"
        '
        'lblExcelFile
        '
        Me.lblExcelFile.AutoSize = True
        Me.lblExcelFile.Location = New System.Drawing.Point(422, 432)
        Me.lblExcelFile.Name = "lblExcelFile"
        Me.lblExcelFile.Size = New System.Drawing.Size(78, 13)
        Me.lblExcelFile.TabIndex = 13
        Me.lblExcelFile.Text = "Excel Data File"
        '
        'txtExcelpath
        '
        Me.txtExcelpath.Location = New System.Drawing.Point(616, 454)
        Me.txtExcelpath.Name = "txtExcelpath"
        Me.txtExcelpath.Size = New System.Drawing.Size(100, 20)
        Me.txtExcelpath.TabIndex = 14
        Me.txtExcelpath.Visible = False
        '
        'btnBrowseExcel
        '
        Me.btnBrowseExcel.Location = New System.Drawing.Point(616, 422)
        Me.btnBrowseExcel.Name = "btnBrowseExcel"
        Me.btnBrowseExcel.Size = New System.Drawing.Size(75, 23)
        Me.btnBrowseExcel.TabIndex = 15
        Me.btnBrowseExcel.Text = "Browse Excel"
        Me.btnBrowseExcel.UseVisualStyleBackColor = True
        Me.btnBrowseExcel.Visible = False
        '
        'lblExcelStatus
        '
        Me.lblExcelStatus.AutoSize = True
        Me.lblExcelStatus.Location = New System.Drawing.Point(422, 454)
        Me.lblExcelStatus.Name = "lblExcelStatus"
        Me.lblExcelStatus.Size = New System.Drawing.Size(92, 13)
        Me.lblExcelStatus.TabIndex = 16
        Me.lblExcelStatus.Text = "Excel Not Loaded"
        '
        'btnAssignSamples
        '
        Me.btnAssignSamples.Location = New System.Drawing.Point(118, 383)
        Me.btnAssignSamples.Name = "btnAssignSamples"
        Me.btnAssignSamples.Size = New System.Drawing.Size(85, 23)
        Me.btnAssignSamples.TabIndex = 17
        Me.btnAssignSamples.Text = "Random Data"
        Me.btnAssignSamples.UseVisualStyleBackColor = True
        '
        'dgvPreview
        '
        Me.dgvPreview.AllowUserToAddRows = False
        Me.dgvPreview.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill
        Me.dgvPreview.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.dgvPreview.Location = New System.Drawing.Point(118, 480)
        Me.dgvPreview.Name = "dgvPreview"
        Me.dgvPreview.ReadOnly = True
        Me.dgvPreview.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
        Me.dgvPreview.Size = New System.Drawing.Size(502, 150)
        Me.dgvPreview.TabIndex = 18
        '
        'FrmProductionAutoEntry
        '
        Me.AcceptButton = Me.btnAdd
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(784, 701)
        Me.Controls.Add(Me.dgvPreview)
        Me.Controls.Add(Me.btnAssignSamples)
        Me.Controls.Add(Me.lblExcelStatus)
        Me.Controls.Add(Me.btnBrowseExcel)
        Me.Controls.Add(Me.txtExcelpath)
        Me.Controls.Add(Me.lblExcelFile)
        Me.Controls.Add(Me.lblStatus)
        Me.Controls.Add(Me.lblTotal)
        Me.Controls.Add(Me.btnExit)
        Me.Controls.Add(Me.btnClear)
        Me.Controls.Add(Me.btnRemove)
        Me.Controls.Add(Me.btnProcess)
        Me.Controls.Add(Me.dgvMeters)
        Me.Controls.Add(Me.btnAdd)
        Me.Controls.Add(Me.txtDespSlno)
        Me.Controls.Add(Me.lblDespSlno)
        Me.Controls.Add(Me.rbManual)
        Me.Controls.Add(Me.rbScan)
        Me.Controls.Add(Me.lblTitle)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle
        Me.MinimizeBox = False
        Me.Name = "FrmProductionAutoEntry"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Production Auto Entry"
        CType(Me.dgvMeters, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvPreview, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents lblTitle As Label
    Friend WithEvents rbScan As RadioButton
    Friend WithEvents rbManual As RadioButton
    Friend WithEvents lblDespSlno As Label
    Friend WithEvents txtDespSlno As TextBox
    Friend WithEvents btnAdd As Button
    Friend WithEvents dgvMeters As DataGridView
    Friend WithEvents btnProcess As Button
    Friend WithEvents btnRemove As Button
    Friend WithEvents btnClear As Button
    Friend WithEvents btnExit As Button
    Friend WithEvents lblTotal As Label
    Friend WithEvents lblStatus As Label
    Friend WithEvents lblExcelFile As Label
    Friend WithEvents txtExcelpath As TextBox
    Friend WithEvents btnBrowseExcel As Button
    Friend WithEvents lblExcelStatus As Label
    Friend WithEvents btnAssignSamples As Button
    Friend WithEvents dgvPreview As DataGridView
End Class
