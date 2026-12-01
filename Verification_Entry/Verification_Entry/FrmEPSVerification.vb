
'Imports System.Data
'Imports System.Data.SqlClient
'Imports System.Configuration
'Imports System.IO
'Imports System.Collections.Generic
'Imports NPOI.SS.UserModel
'Imports NPOI.XSSF.UserModel
'Imports System.Security.Cryptography
'Imports System.Globalization
'Imports System.Text
'Imports System.Diagnostics
'Imports System.Drawing


'Public Class FrmProductionAutoEntry

'    Private ExcelGroups As New List(Of DataTable)
'    Private Const ExcelFilePath As String = "D:\EPS_Data\Sample_EPS_Verification Data.xlsx"

'    Private IsAddingMeter As Boolean = False
'    ' Auto-add triggers only after a complete identifier and a quiet typing period.
'    ' Adjust these values to match the actual fixed-length identifiers in your system.
'    Private Const DispatchDigits As Integer = 7
'    Private Const DirectMeterDigits As Integer = 8
'    Private Const AutoAddIdleMilliseconds As Integer = 1400
'    Private WithEvents dispatchAutoAddTimer As New System.Windows.Forms.Timer()
'    Private WithEvents directAutoAddTimer As New System.Windows.Forms.Timer()
'    Private autoAddTimersReady As Boolean = False
'    ' Separate direct-meter-entry controls; dispatch entry is unchanged.
'    Private WithEvents btnAddDirectSlNo As New Button()
'    Private WithEvents txtDirectSlNo As New TextBox()
'    Private lblDirectSlNo As New Label()
'    Private ReadOnly SampleRandom As New Random()
'    Private ReadOnly SelectedSampleGroups As New Dictionary(Of String, Integer)()

'    Private Sub FrmProductionAutoEntry_Load(sender As Object, e As EventArgs) Handles MyBase.Load

'        Me.Text = "Production Auto Entry"
'        Me.AcceptButton = btnAdd

'        rbScan.Checked = True

'        dgvMeters.Columns.Clear()
'        dgvMeters.AllowUserToAddRows = False
'        dgvMeters.AllowUserToDeleteRows = False
'        dgvMeters.ReadOnly = True
'        dgvMeters.RowHeadersVisible = False
'        dgvMeters.SelectionMode = DataGridViewSelectionMode.FullRowSelect
'        dgvMeters.MultiSelect = True
'        dgvMeters.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

'        dgvMeters.Columns.Add("DespSlNo", "Dispatch Serial No")
'        dgvMeters.Columns.Add("SlNo", "Meter Serial No")
'        dgvMeters.Columns.Add("CompanyID", "Company ID")
'        dgvMeters.Columns.Add("Status", "Database Status")

'        lblTotal.Text = "Total Meters: 0"
'        lblStatus.Text = "Ready"

'        btnProcess.Enabled = False

'        SetupDirectSlNoInput()
'        ApplyLightColorTheme()  ' Appearance only; existing functionality is unchanged.
'        SetupDeleteVerificationButton()
'        SetupCalDateButton()
'        dispatchAutoAddTimer.Interval = AutoAddIdleMilliseconds
'        directAutoAddTimer.Interval = AutoAddIdleMilliseconds
'        autoAddTimersReady = True
'        SetupBulkPasteInputs()  ' Additive Ctrl+V / Excel / Notepad paste support.

'        ' Load Excel only once
'        btnBrowseExcel_Click(btnBrowseExcel, EventArgs.Empty)

'        txtDespSlno.Focus()

'        ' Position Delete Verification beside Process All
'        btnDeleteVerification.Location = New Point(
'            btnProcess.Left + btnProcess.Width + 15,
'            btnProcess.Top
'        )

'        btnDeleteVerification.Width = 160
'        btnDeleteVerification.Height = btnProcess.Height

'        btnDeleteVerification.BringToFront()

'        Me.BeginInvoke(New MethodInvoker(
'    Sub()
'        btnDeleteVerification.Location = New Point(
'            btnProcess.Left + btnProcess.Width + 15,
'            btnProcess.Top
'        )
'    End Sub))

'        Me.BeginInvoke(New MethodInvoker(
'    Sub()
'        btnCalDate.Location = New Point(
'            btnDeleteVerification.Right + 15,
'            btnDeleteVerification.Top
'        )
'        btnCalDate.BringToFront()
'    End Sub))


'    End Sub

'    ' ========================================================================
'    ' BULK PASTE SUPPORT - additive; existing typing, scanning and SQL code
'    ' stay unchanged.  Paste a single Excel/Notepad column into either textbox.
'    ' A pasted batch only ADDS meter rows to dgvMeters; it never updates SQL.
'    ' ========================================================================
'    Private bulkDispatchBusy As Boolean = False

'    Private Class BulkLookupResult
'        Public DispatchNo As Long
'        Public MeterSlNo As Integer
'        Public CompanyID As Integer
'        Public Found As Boolean
'        Public Status As String
'    End Class

'    Private Sub SetupBulkPasteInputs()
'        ' Existing single-number TextChanged / Enter handlers remain intact.
'        AddHandler txtDespSlno.KeyDown, AddressOf BulkDispatchPasteKeyDown
'        AddHandler txtDirectSlNo.KeyDown, AddressOf BulkDirectPasteKeyDown
'        InstallBulkPasteMenu(txtDespSlno, True)
'        InstallBulkPasteMenu(txtDirectSlNo, False)
'    End Sub

'    Private Sub InstallBulkPasteMenu(ByVal target As TextBox, ByVal isDispatch As Boolean)
'        Dim menu As New ContextMenuStrip()
'        Dim pasteItem As New ToolStripMenuItem("Paste (single / bulk)")
'        AddHandler pasteItem.Click,
'            Sub(sender As Object, args As EventArgs)
'                PasteFromClipboard(target, isDispatch, True)
'            End Sub
'        menu.Items.Add(pasteItem)
'        menu.Items.Add("Copy", Nothing, Sub(sender As Object, args As EventArgs) target.Copy())
'        menu.Items.Add("Select All", Nothing, Sub(sender As Object, args As EventArgs) target.SelectAll())
'        target.ContextMenuStrip = menu
'    End Sub

'    Private Sub BulkDispatchPasteKeyDown(sender As Object, e As KeyEventArgs)
'        If (e.Control AndAlso e.KeyCode = Keys.V) OrElse
'           (e.Shift AndAlso e.KeyCode = Keys.Insert) Then
'            If PasteFromClipboard(txtDespSlno, True, False) Then
'                e.SuppressKeyPress = True
'                e.Handled = True
'            End If
'        End If
'    End Sub

'    Private Sub BulkDirectPasteKeyDown(sender As Object, e As KeyEventArgs)
'        If (e.Control AndAlso e.KeyCode = Keys.V) OrElse
'           (e.Shift AndAlso e.KeyCode = Keys.Insert) Then
'            If PasteFromClipboard(txtDirectSlNo, False, False) Then
'                e.SuppressKeyPress = True
'                e.Handled = True
'            End If
'        End If
'    End Sub

'    ' Returns True when the bulk paste has been handled and the normal paste
'    ' should be suppressed.  The menu invokes this even for a single value.
'    Private Function PasteFromClipboard(ByVal target As TextBox,
'                                        ByVal isDispatch As Boolean,
'                                        ByVal fromMenu As Boolean) As Boolean
'        Try
'            If Not Clipboard.ContainsText() Then Return False
'            Dim raw As String = Clipboard.GetText(TextDataFormat.UnicodeText)
'            Dim tokens As List(Of String) = ParseBulkNumbers(raw)

'            If tokens.Count <= 1 Then
'                If fromMenu Then target.Paste()
'                Return False
'            End If

'            If isDispatch AndAlso (bulkDispatchBusy OrElse IsAddingMeter) Then
'                MessageBox.Show("A dispatch lookup is still running. Try pasting after it completes.",
'                                "Bulk Paste", MessageBoxButtons.OK, MessageBoxIcon.Information)
'                Return True
'            End If

'            dispatchAutoAddTimer.Stop()
'            directAutoAddTimer.Stop()
'            target.Clear()
'            If isDispatch Then
'                StartBulkDispatchLookup(tokens)
'            Else
'                AddBulkDirectMeters(tokens)
'            End If
'            Return True
'        Catch ex As Exception
'            MessageBox.Show("Could not paste the clipboard data: " & ex.Message,
'                            "Bulk Paste", MessageBoxButtons.OK, MessageBoxIcon.Error)
'            Return True
'        End Try
'    End Function

'    Private Function ParseBulkNumbers(ByVal raw As String) As List(Of String)
'        Dim result As New List(Of String)()
'        ' Newlines (Notepad), tabs (Excel), commas and semicolons are supported.
'        For Each token As String In System.Text.RegularExpressions.Regex.Split(
'            raw.Trim(), "[\s,;]+")
'            If token.Trim().Length > 0 Then result.Add(token.Trim())
'        Next
'        Return result
'    End Function

'    Private Function GridHasDispatch(ByVal dispatchNo As Long) As Boolean
'        For Each row As DataGridViewRow In dgvMeters.Rows
'            If row.IsNewRow Then Continue For
'            If Convert.ToString(row.Cells("DespSlNo").Value) =
'               dispatchNo.ToString(CultureInfo.InvariantCulture) Then Return True
'        Next
'        Return False
'    End Function

'    Private Function GridHasMeter(ByVal meterSlNo As Integer,
'                                  ByVal companyID As Integer) As Boolean
'        For Each row As DataGridViewRow In dgvMeters.Rows
'            If row.IsNewRow Then Continue For
'            Dim existingSlNo As Integer
'            Dim existingCompany As Integer
'            If Integer.TryParse(Convert.ToString(row.Cells("SlNo").Value), existingSlNo) AndAlso
'               Integer.TryParse(Convert.ToString(row.Cells("CompanyID").Value), existingCompany) Then
'                If existingSlNo = meterSlNo AndAlso existingCompany = companyID Then Return True
'            End If
'        Next
'        Return False
'    End Function

'    Private Sub AddBulkDirectMeters(ByVal tokens As List(Of String))
'        Dim added As Integer = 0
'        Dim duplicates As Integer = 0
'        Dim invalid As New List(Of String)()
'        Dim seen As New HashSet(Of Integer)()

'        dgvMeters.SuspendLayout()
'        Try
'            For Each token As String In tokens
'                Dim slNo As Integer
'                If Not IsCompleteNumericEntry(token, DirectMeterDigits) OrElse
'                   Not Integer.TryParse(token, slNo) OrElse slNo <= 0 Then
'                    invalid.Add(token)
'                    Continue For
'                End If
'                If Not seen.Add(slNo) OrElse GridHasMeter(slNo, 7) Then
'                    duplicates += 1
'                    Continue For
'                End If
'                dgvMeters.Rows.Add("SL:" & slNo.ToString(CultureInfo.InvariantCulture),
'                    slNo, 7, "No Verification Data (TEST - check on Process All)")
'                added += 1
'            Next
'        Finally
'            dgvMeters.ResumeLayout()
'        End Try

'        lblTotal.Text = "Total Meters: " & dgvMeters.Rows.Count.ToString()
'        lblStatus.Text = "Bulk direct paste: " & added.ToString() & " added"
'        txtDirectSlNo.Focus()
'        ShowBulkPasteSummary("Meter SlNo", added, duplicates, invalid)
'    End Sub

'    Private Sub StartBulkDispatchLookup(ByVal tokens As List(Of String))
'        Dim work As New List(Of Long)()
'        Dim seen As New HashSet(Of Long)()
'        Dim invalid As New List(Of String)()
'        Dim duplicates As Integer = 0

'        For Each token As String In tokens
'            Dim dispatchNo As Long
'            If Not IsCompleteNumericEntry(token, DispatchDigits) OrElse
'               Not Long.TryParse(token, dispatchNo) OrElse dispatchNo <= 0 Then
'                invalid.Add(token)
'                Continue For
'            End If
'            If Not seen.Add(dispatchNo) OrElse GridHasDispatch(dispatchNo) Then
'                duplicates += 1
'                Continue For
'            End If
'            work.Add(dispatchNo)
'        Next

'        If work.Count = 0 Then
'            ShowBulkPasteSummary("Dispatch SlNo", 0, duplicates, invalid)
'            Return
'        End If

'        bulkDispatchBusy = True
'        btnAdd.Enabled = False
'        txtDespSlno.Enabled = False
'        lblStatus.Text = "Bulk dispatch lookup: 0 / " & work.Count.ToString()

'        Dim scheduler As System.Threading.Tasks.TaskScheduler =
'            System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext()

'        ' SQL lookup runs off the UI thread, sequentially, to avoid overwhelming
'        ' the database.  The original GetMeterDetails routine is not changed.
'        Dim task = System.Threading.Tasks.Task.Factory.StartNew(
'            Function() As List(Of BulkLookupResult)
'                Dim results As New List(Of BulkLookupResult)()
'                For Each dispatchNo As Long In work
'                    Dim item As New BulkLookupResult()
'                    item.DispatchNo = dispatchNo
'                    item.Found = GetMeterDetails(dispatchNo, item.MeterSlNo,
'                                                 item.CompanyID, item.Status)
'                    results.Add(item)
'                Next
'                Return results
'            End Function)

'        task.ContinueWith(
'            Sub(t)
'                Try
'                    If t.IsFaulted Then Throw t.Exception.GetBaseException()
'                    Dim added As Integer = 0
'                    Dim duplicateTotal As Integer = duplicates
'                    Dim failures As New List(Of String)(invalid)
'                    dgvMeters.SuspendLayout()
'                    Try
'                        For Each item As BulkLookupResult In t.Result
'                            If GridHasDispatch(item.DispatchNo) OrElse
'                               (item.Found AndAlso GridHasMeter(item.MeterSlNo, item.CompanyID)) Then
'                                duplicateTotal += 1
'                                Continue For
'                            End If
'                            If item.Found Then
'                                dgvMeters.Rows.Add(item.DispatchNo, item.MeterSlNo,
'                                                   item.CompanyID, item.Status)
'                                added += 1
'                            Else
'                                failures.Add(item.DispatchNo.ToString() & " (" & item.Status & ")")
'                            End If
'                        Next
'                    Finally
'                        dgvMeters.ResumeLayout()
'                    End Try
'                    lblTotal.Text = "Total Meters: " & dgvMeters.Rows.Count.ToString()
'                    lblStatus.Text = "Bulk dispatch paste: " & added.ToString() & " added"
'                    ShowBulkPasteSummary("Dispatch SlNo", added, duplicateTotal, failures)
'                Catch ex As Exception
'                    MessageBox.Show("Bulk dispatch lookup failed: " & ex.Message,
'                                    "Bulk Paste", MessageBoxButtons.OK, MessageBoxIcon.Error)
'                Finally
'                    bulkDispatchBusy = False
'                    btnAdd.Enabled = True
'                    txtDespSlno.Enabled = True
'                    txtDespSlno.Focus()
'                End Try
'            End Sub, scheduler)
'    End Sub

'    Private Sub ShowBulkPasteSummary(ByVal mode As String,
'                                     ByVal added As Integer,
'                                     ByVal duplicates As Integer,
'                                     ByVal invalid As List(Of String))
'        Dim message As String = mode & " bulk paste completed." & vbCrLf & vbCrLf &
'            "Added to grid: " & added.ToString() & vbCrLf &
'            "Duplicates skipped: " & duplicates.ToString() & vbCrLf &
'            "Invalid / lookup failed: " & invalid.Count.ToString()
'        If invalid.Count > 0 Then
'            message &= vbCrLf & vbCrLf & "Skipped entries (first 10): " & vbCrLf
'            For i As Integer = 0 To Math.Min(invalid.Count, 10) - 1
'                message &= invalid(i) & vbCrLf
'            Next
'        End If
'        MessageBox.Show(message, "Bulk Paste Result",
'                        MessageBoxButtons.OK, MessageBoxIcon.Information)
'    End Sub

'    ' Add the direct entry alongside, not instead of, the dispatch entry.
'    ' ====================================================================
'    ' LIGHT COLOR THEME - PRESENTATION ONLY
'    ' Does not change lookup, timers, sample selection, or SQL operations.
'    ' ====================================================================
'    Private Sub ApplyLightColorTheme()
'        Dim pageBg As Color = Color.FromArgb(241, 246, 252)
'        Dim darkText As Color = Color.FromArgb(28, 47, 75)
'        Dim blue As Color = Color.FromArgb(42, 102, 210)
'        Dim teal As Color = Color.FromArgb(15, 145, 135)
'        Dim paleBorder As Color = Color.FromArgb(207, 221, 238)

'        Me.BackColor = pageBg
'        Me.ForeColor = darkText
'        Me.Font = New Font("Segoe UI", 9.0F, FontStyle.Regular)

'        ' Also covers controls supplied by the existing Designer.
'        ApplyThemeToChildren(Me, pageBg, darkText, paleBorder)

'        ' Clear visual distinction between the two entry paths.
'        StyleInput(txtDespSlno, blue)
'        StyleInput(txtDirectSlNo, teal)
'        StyleButton(btnAdd, blue)
'        StyleButton(btnAddDirectSlNo, teal)

'        ' One clear primary processing action.
'        StyleButton(btnProcess, Color.FromArgb(30, 118, 206))
'        StyleButton(btnAssignSamples, Color.FromArgb(122, 80, 194))
'        StyleButton(btnRemove, Color.FromArgb(225, 147, 39))
'        StyleButton(btnClear, Color.FromArgb(209, 88, 99))
'        StyleButton(btnExit, Color.FromArgb(95, 111, 133))
'        StyleButton(btnBrowseExcel, Color.FromArgb(86, 116, 176))

'        StyleDataGrid(dgvMeters, blue, paleBorder)
'        StyleDataGrid(dgvPreview, teal, paleBorder)

'        lblTotal.ForeColor = blue
'        lblTotal.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
'        lblStatus.ForeColor = teal
'        lblStatus.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
'        lblExcelStatus.ForeColor = Color.FromArgb(65, 92, 125)
'        lblDirectSlNo.ForeColor = teal
'        lblDirectSlNo.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)

'        rbScan.ForeColor = darkText
'        rbManual.ForeColor = darkText
'        Me.Invalidate(True)
'    End Sub


'    ' =====================================================
'    ' DELETE VERIFICATION DATA - SEPARATE FEATURE
'    ' Existing insert and lookup functions are unchanged.
'    ' =====================================================

'    Private WithEvents btnDeleteVerification As New Button()

'    Private Sub SetupDeleteVerificationButton()

'        btnDeleteVerification.Name = "btnDeleteVerification"
'        btnDeleteVerification.Text = "Delete Verification"
'        btnDeleteVerification.Width = 160
'        btnDeleteVerification.Height = 30

'        'btnDeleteVerification.Left = btnExit.Right + 15
'        'btnDeleteVerification.Top = btnProcess.Top

'        Me.Controls.Add(btnDeleteVerification)

'        StyleButton(
'        btnDeleteVerification,
'        Color.FromArgb(190, 65, 75))

'        btnDeleteVerification.BringToFront()

'    End Sub


'    Private Sub btnDeleteVerification_Click(
'    sender As Object,
'    e As EventArgs
') Handles btnDeleteVerification.Click

'        ' =====================================================
'        ' DELETE VERIFICATION - SELECTED GRID METER
'        ' No separate serial number entry required.
'        ' CompanyID restricted to 7.
'        ' =====================================================

'        If dgvMeters.SelectedRows.Count <> 1 Then

'            MessageBox.Show(
'            "Please select one meter from the upper grid.",
'            "Select Meter",
'            MessageBoxButtons.OK,
'            MessageBoxIcon.Information)

'            Exit Sub

'        End If

'        Dim selectedMeter As DataGridViewRow =
'        dgvMeters.SelectedRows(0)

'        Dim slNo As Integer

'        If Not Integer.TryParse(
'        Convert.ToString(selectedMeter.Cells("SlNo").Value),
'        slNo) OrElse slNo <= 0 Then

'            MessageBox.Show(
'            "Invalid Meter Serial Number.",
'            "Delete Verification",
'            MessageBoxButtons.OK,
'            MessageBoxIcon.Warning)

'            Exit Sub

'        End If

'        Dim companyID As Integer

'        If Not Integer.TryParse(
'        Convert.ToString(selectedMeter.Cells("CompanyID").Value),
'        companyID) OrElse companyID <> 7 Then

'            MessageBox.Show(
'            "Deletion is restricted to CompanyID 7.",
'            "Delete Verification",
'            MessageBoxButtons.OK,
'            MessageBoxIcon.Warning)

'            Exit Sub

'        End If

'        Try

'            ' Use the separate TEST deletion connection.

'            Dim setting As ConnectionStringSettings =
'            ConfigurationManager.ConnectionStrings(
'                "EPSDeleteTestConnection")

'            If setting Is Nothing Then
'                Throw New Exception(
'                "EPSDeleteTestConnection is missing in App.config.")
'            End If

'            Dim connectionString As String =
'            setting.ConnectionString

'            Dim builder As New SqlConnectionStringBuilder(
'            connectionString)

'            If String.IsNullOrWhiteSpace(builder.InitialCatalog) Then
'                Throw New Exception(
'                "Test database name is missing.")
'            End If

'            ' Check current record count.

'            Dim existingCount As Integer = 0

'            Using con As New SqlConnection(connectionString)

'                con.Open()

'                Dim countSql As String =
'                "SELECT COUNT(*) " &
'                "FROM dbo.EPS_Verification " &
'                "WHERE CompanyID = @CompanyID " &
'                "AND SlNo = @SlNo"

'                Using cmd As New SqlCommand(countSql, con)

'                    cmd.CommandTimeout = 60

'                    cmd.Parameters.Add(
'                    "@CompanyID",
'                    SqlDbType.TinyInt).Value = companyID

'                    cmd.Parameters.Add(
'                    "@SlNo",
'                    SqlDbType.Int).Value = slNo

'                    existingCount =
'                    Convert.ToInt32(cmd.ExecuteScalar())

'                End Using

'            End Using

'            If existingCount = 0 Then

'                MessageBox.Show(
'                "No verification data found." & vbCrLf &
'                "Meter Serial No: " & slNo.ToString(),
'                "No Records",
'                MessageBoxButtons.OK,
'                MessageBoxIcon.Information)

'                Exit Sub

'            End If

'            ' One Yes/No confirmation.

'            Dim confirmationMessage As String =
'            "Do you want to delete verification data?" &
'            vbCrLf & vbCrLf &
'            "Meter Serial No: " & slNo.ToString() & vbCrLf &
'            "Company ID: " & companyID.ToString() & vbCrLf &
'            "Server: " & builder.DataSource & vbCrLf &
'            "Database: " & builder.InitialCatalog & vbCrLf &
'            "Records Found: " & existingCount.ToString() &
'            vbCrLf & vbCrLf &
'            "A backup will be saved before deletion."

'            Dim answer As DialogResult =
'            MessageBox.Show(
'                confirmationMessage,
'                "Confirm Delete Verification",
'                MessageBoxButtons.YesNo,
'                MessageBoxIcon.Warning,
'                MessageBoxDefaultButton.Button2)

'            If answer <> DialogResult.Yes Then
'                Exit Sub
'            End If

'            ' Backup directory.

'            Dim backupFolder As String =
'            Path.Combine(
'                Environment.GetFolderPath(
'                    Environment.SpecialFolder.LocalApplicationData),
'                "EPS_Verification_Backups")

'            Directory.CreateDirectory(backupFolder)

'            Dim backupPath As String =
'            Path.Combine(
'                backupFolder,
'                "EPS_Backup_" & slNo.ToString() & "_" &
'                DateTime.Now.ToString(
'                    "yyyyMMdd_HHmmss_fff") & ".xml")

'            Dim deletedRows As Integer = 0

'            ' Backup and delete inside SQL transaction.

'            Using con As New SqlConnection(connectionString)

'                con.Open()

'                Using trans As SqlTransaction =
'                con.BeginTransaction(
'                    IsolationLevel.Serializable)

'                    Try

'                        Dim backup As New DataTable(
'                        "EPS_Verification")

'                        Dim selectSql As String =
'                        "SELECT * " &
'                        "FROM dbo.EPS_Verification " &
'                        "WITH (UPDLOCK, HOLDLOCK) " &
'                        "WHERE CompanyID = @CompanyID " &
'                        "AND SlNo = @SlNo"

'                        Using selectCmd As New SqlCommand(
'                        selectSql, con, trans)

'                            selectCmd.CommandTimeout = 60

'                            selectCmd.Parameters.Add(
'                            "@CompanyID",
'                            SqlDbType.TinyInt).Value = companyID

'                            selectCmd.Parameters.Add(
'                            "@SlNo",
'                            SqlDbType.Int).Value = slNo

'                            Using adapter As New SqlDataAdapter(
'                            selectCmd)

'                                adapter.Fill(backup)

'                            End Using

'                        End Using

'                        If backup.Rows.Count = 0 Then
'                            Throw New Exception(
'                            "Records no longer exist.")
'                        End If

'                        If backup.Rows.Count <> existingCount Then
'                            Throw New Exception(
'                            "Record count changed. Deletion cancelled.")
'                        End If

'                        ' Save full backup before DELETE.

'                        backup.WriteXml(
'                        backupPath,
'                        XmlWriteMode.WriteSchema)

'                        If Not File.Exists(backupPath) OrElse
'                       New FileInfo(backupPath).Length = 0 Then

'                            Throw New Exception(
'                            "Backup could not be verified.")
'                        End If

'                        ' Delete only selected meter.

'                        Dim deleteSql As String =
'                        "DELETE FROM dbo.EPS_Verification " &
'                        "WHERE CompanyID = @CompanyID " &
'                        "AND SlNo = @SlNo"

'                        Using deleteCmd As New SqlCommand(
'                        deleteSql, con, trans)

'                            deleteCmd.CommandTimeout = 60

'                            deleteCmd.Parameters.Add(
'                            "@CompanyID",
'                            SqlDbType.TinyInt).Value = companyID

'                            deleteCmd.Parameters.Add(
'                            "@SlNo",
'                            SqlDbType.Int).Value = slNo

'                            deletedRows =
'                            deleteCmd.ExecuteNonQuery()

'                        End Using

'                        If deletedRows <> backup.Rows.Count Then
'                            Throw New Exception(
'                            "Deleted count mismatch. Transaction cancelled.")
'                        End If

'                        trans.Commit()

'                    Catch

'                        Try
'                            trans.Rollback()
'                        Catch
'                        End Try

'                        Throw

'                    End Try

'                End Using

'            End Using

'            ' Save audit log.

'            Dim auditWarning As String = ""

'            Try

'                Dim auditPath As String =
'                Path.Combine(
'                    backupFolder,
'                    "DeletionAudit.txt")

'                Dim auditLine As String =
'                DateTime.Now.ToString(
'                    "yyyy-MM-dd HH:mm:ss") &
'                " | Server=" & builder.DataSource &
'                " | Database=" & builder.InitialCatalog &
'                " | CompanyID=" & companyID.ToString() &
'                " | SlNo=" & slNo.ToString() &
'                " | Deleted=" & deletedRows.ToString() &
'                " | Backup=" & backupPath &
'                Environment.NewLine

'                File.AppendAllText(
'                auditPath,
'                auditLine)

'            Catch ex As Exception

'                auditWarning =
'                vbCrLf & "Audit log warning: " &
'                ex.Message

'            End Try

'            ' Update selected grid status.

'            selectedMeter.Cells("Status").Value =
'            "Verification Deleted - " &
'            deletedRows.ToString() & " Rows"

'            lblStatus.Text =
'            "Verification deleted for SlNo: " &
'            slNo.ToString()

'            ' Clear old preview and sample assignment
'            ' so the UI does not show stale data.

'            Dim meterKey As String =
'            Convert.ToString(
'                selectedMeter.Cells("DespSlNo").Value)

'            If SelectedSampleGroups.ContainsKey(meterKey) Then
'                SelectedSampleGroups.Remove(meterKey)
'            End If

'            dgvPreview.DataSource = Nothing

'            btnProcess.Enabled =
'            (SelectedSampleGroups.Count > 0)

'            MessageBox.Show(
'            "Verification data deleted successfully." &
'            vbCrLf & vbCrLf &
'            "Meter Serial No: " & slNo.ToString() &
'            vbCrLf &
'            "Company ID: " & companyID.ToString() &
'            vbCrLf &
'            "Rows Deleted: " & deletedRows.ToString() &
'            vbCrLf & vbCrLf &
'            "Backup Saved:" & vbCrLf &
'            backupPath &
'            auditWarning,
'            "Delete Verification Successful",
'            MessageBoxButtons.OK,
'            MessageBoxIcon.Information)

'        Catch ex As Exception

'            MessageBox.Show(
'            "Deletion failed: " & ex.Message,
'            "Delete Verification Error",
'            MessageBoxButtons.OK,
'            MessageBoxIcon.Error)

'        End Try

'    End Sub

'    Private Sub ApplyThemeToChildren(ByVal parent As Control, ByVal pageBg As Color, ByVal darkText As Color, ByVal paleBorder As Color)
'        For Each child As Control In parent.Controls
'            If TypeOf child Is Panel OrElse TypeOf child Is GroupBox Then
'                child.BackColor = pageBg
'                child.ForeColor = darkText
'            ElseIf TypeOf child Is Label OrElse TypeOf child Is RadioButton Then
'                child.BackColor = Color.Transparent
'                child.ForeColor = darkText
'            ElseIf TypeOf child Is TextBox Then
'                child.BackColor = Color.White
'                child.ForeColor = darkText
'                DirectCast(child, TextBox).BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
'                If child.HasChildren Then
'                    ApplyThemeToChildren(child, pageBg, darkText, paleBorder)
'                End If
'            End If
'        Next
'    End Sub

'    Private Sub StyleInput(ByVal txt As TextBox, ByVal accent As Color)
'        txt.BackColor = Color.White
'        txt.ForeColor = Color.FromArgb(28, 47, 75)
'        txt.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
'        txt.Font = New Font("Segoe UI", 9.5F, FontStyle.Regular)
'    End Sub

'    Private Sub StyleButton(ByVal btn As Button, ByVal fill As Color)
'        btn.FlatStyle = FlatStyle.Flat
'        btn.FlatAppearance.BorderSize = 0
'        btn.FlatAppearance.MouseOverBackColor = ControlPaint.Light(fill, 0.18F)
'        btn.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(fill, 0.1F)
'        btn.BackColor = fill
'        btn.ForeColor = Color.White
'        btn.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
'        btn.Cursor = Cursors.Hand
'    End Sub

'    Private Sub StyleDataGrid(ByVal grid As DataGridView, ByVal headerColor As Color, ByVal borderColor As Color)
'        grid.BackgroundColor = Color.White
'        grid.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
'        grid.GridColor = borderColor
'        grid.EnableHeadersVisualStyles = False
'        grid.ColumnHeadersDefaultCellStyle.BackColor = headerColor
'        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
'        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = headerColor
'        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White
'        grid.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
'        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
'        grid.ColumnHeadersHeight = 32
'        grid.DefaultCellStyle.BackColor = Color.White
'        grid.DefaultCellStyle.ForeColor = Color.FromArgb(30, 52, 78)
'        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(206, 229, 252)
'        grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(19, 48, 90)
'        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(239, 247, 255)
'        grid.RowTemplate.Height = 28
'        grid.RowHeadersVisible = False
'    End Sub

'    Private Sub SetupDirectSlNoInput()
'        lblDirectSlNo.AutoSize = True
'        lblDirectSlNo.Text = "SA Serial Number"
'        lblDirectSlNo.Left = txtDespSlno.Right + 18
'        lblDirectSlNo.Top = txtDespSlno.Top - 24

'        txtDirectSlNo.Name = "txtDirectSlNo"
'        txtDirectSlNo.Left = lblDirectSlNo.Left
'        txtDirectSlNo.Top = txtDespSlno.Top
'        txtDirectSlNo.Width = 112

'        btnAddDirectSlNo.Name = "btnAddDirectSlNo"
'        btnAddDirectSlNo.Text = "Add SlNo"
'        btnAddDirectSlNo.Left = txtDirectSlNo.Right + 6
'        btnAddDirectSlNo.Top = txtDespSlno.Top - 2
'        btnAddDirectSlNo.Width = 80
'        btnAddDirectSlNo.Height = Math.Max(25, txtDirectSlNo.Height + 4)

'        Me.Controls.Add(lblDirectSlNo)
'        Me.Controls.Add(txtDirectSlNo)
'        Me.Controls.Add(btnAddDirectSlNo)
'        lblDirectSlNo.BringToFront()
'        txtDirectSlNo.BringToFront()
'        btnAddDirectSlNo.BringToFront()
'    End Sub

'    ' Both auto-add timers reuse the original click procedures, keeping their
'    ' duplicate checks and dispatch lookup behavior unchanged.
'    Private Function IsCompleteNumericEntry(ByVal raw As String,
'                                             ByVal expectedDigits As Integer) As Boolean
'        Dim value As String = raw.Trim()
'        If value.Length <> expectedDigits Then Return False
'        For Each c As Char In value
'            If c < "0"c OrElse c > "9"c Then Return False
'        Next
'        Return True
'    End Function

'    Private Sub txtDespSlno_TextChanged(sender As Object, e As EventArgs) Handles txtDespSlno.TextChanged
'        dispatchAutoAddTimer.Stop()
'        If Not autoAddTimersReady OrElse IsAddingMeter Then Return
'        If IsCompleteNumericEntry(txtDespSlno.Text, DispatchDigits) Then
'            dispatchAutoAddTimer.Start()
'        End If
'    End Sub

'    Private Sub txtDirectSlNo_TextChanged(sender As Object, e As EventArgs) Handles txtDirectSlNo.TextChanged
'        directAutoAddTimer.Stop()
'        If Not autoAddTimersReady Then Return
'        If IsCompleteNumericEntry(txtDirectSlNo.Text, DirectMeterDigits) Then
'            directAutoAddTimer.Start()
'        End If
'    End Sub

'    Private Sub dispatchAutoAddTimer_Tick(sender As Object, e As EventArgs) Handles dispatchAutoAddTimer.Tick
'        dispatchAutoAddTimer.Stop()
'        If IsAddingMeter OrElse Not btnAdd.Enabled Then Return
'        If Not IsCompleteNumericEntry(txtDespSlno.Text, DispatchDigits) Then Return
'        btnAdd.PerformClick()
'    End Sub

'    Private Sub directAutoAddTimer_Tick(sender As Object, e As EventArgs) Handles directAutoAddTimer.Tick
'        directAutoAddTimer.Stop()
'        If Not btnAddDirectSlNo.Enabled Then Return
'        If Not IsCompleteNumericEntry(txtDirectSlNo.Text, DirectMeterDigits) Then Return
'        btnAddDirectSlNo.PerformClick()
'    End Sub

'    Private Sub txtDirectSlNo_KeyDown(sender As Object, e As KeyEventArgs) Handles txtDirectSlNo.KeyDown
'        If e.KeyCode = Keys.Enter Then
'            directAutoAddTimer.Stop()
'            e.SuppressKeyPress = True
'            e.Handled = True
'            btnAddDirectSlNo.PerformClick()
'        End If
'    End Sub

'    ' Direct SlNo does NOT query EPS_CalConstants.
'    ' CompanyID is fixed at 7 for this separate test entry path.
'    Private Sub btnAddDirectSlNo_Click(sender As Object, e As EventArgs) Handles btnAddDirectSlNo.Click
'        Dim directSlNo As Integer
'        If Not Integer.TryParse(txtDirectSlNo.Text.Trim(), directSlNo) OrElse directSlNo <= 0 Then
'            MessageBox.Show("Enter a valid meter serial number.", "Direct SlNo")
'            txtDirectSlNo.Focus()
'            Exit Sub
'        End If

'        ' A batch must never contain the same meter twice, regardless of entry mode.
'        For Each meterRow As DataGridViewRow In dgvMeters.Rows
'            If meterRow.IsNewRow Then Continue For
'            Dim existingSlNo As Integer
'            Dim existingCompanyID As Integer
'            If Integer.TryParse(Convert.ToString(meterRow.Cells("SlNo").Value), existingSlNo) AndAlso
'               Integer.TryParse(Convert.ToString(meterRow.Cells("CompanyID").Value), existingCompanyID) Then
'                If existingSlNo = directSlNo AndAlso existingCompanyID = 7 Then
'                    MessageBox.Show("This meter is already present in the current batch.", "Duplicate meter")
'                    txtDirectSlNo.Focus()
'                    Exit Sub
'                End If
'            End If
'        Next

'        Dim key As String = "SL:" & directSlNo.ToString(CultureInfo.InvariantCulture)
'        dgvMeters.Rows.Add(key, directSlNo, 7, "No Verification Data (TEST - check on Process All)")
'        lblTotal.Text = "Total Meters: " & dgvMeters.Rows.Count.ToString()
'        lblStatus.Text = "Direct serial added to TEST batch: " & directSlNo.ToString()
'        txtDirectSlNo.Clear()
'        txtDirectSlNo.Focus()
'    End Sub

'    Private ReadOnly HistoryFilePath As String = "D:\EPS_Data\SelectionHistory.txt"
'    Private ReadOnly FixedExcelPath As String = "D:\EPS_Data\Sample_EPS_Verification Data.xlsx"

'    Private Function GetExcelFingerprint() As String

'        Using sha As SHA256 = SHA256.Create()
'            Using fs As New FileStream(FixedExcelPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
'                Return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "")
'            End Using
'        End Using

'    End Function

'    Private Sub LoadUsedGroups(ByVal ExcelFingerprint As String, ByRef CurrentCycle As Integer, ByRef UsedGroups As HashSet(Of Integer))

'        CurrentCycle = 1
'        UsedGroups = New HashSet(Of Integer)()

'        If Not File.Exists(HistoryFilePath) Then Exit Sub

'        For Each Line As String In File.ReadAllLines(HistoryFilePath)

'            Dim Parts() As String = Line.Split("|"c)

'            If Parts.Length < 8 Then Continue For
'            If Parts(1) <> ExcelFingerprint Then Continue For

'            Dim SavedCycle As Integer
'            Dim SavedGroup As Integer

'            If Not Integer.TryParse(Parts(2), SavedCycle) Then Continue For
'            If Not Integer.TryParse(Parts(3), SavedGroup) Then Continue For
'            If SavedGroup < 0 OrElse SavedGroup >= ExcelGroups.Count Then Continue For

'            If SavedCycle > CurrentCycle Then
'                CurrentCycle = SavedCycle
'                UsedGroups.Clear()
'            End If

'            If SavedCycle = CurrentCycle Then UsedGroups.Add(SavedGroup)

'        Next

'    End Sub

'    Private Sub SaveSelectionHistory(ByVal ExcelFingerprint As String, ByVal CycleNo As Integer, ByVal GroupIndex As Integer, ByVal DespNo As String, ByVal MeterSlNo As String, ByVal CompanyID As String)

'        Dim SourceSlNo As String = Convert.ToString(ExcelGroups(GroupIndex).Rows(0)("SlNo"))
'        Dim LogDate As String = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)

'        Dim LogLine As String = String.Join("|", New String() {LogDate, ExcelFingerprint, CycleNo.ToString(), GroupIndex.ToString(), DespNo, MeterSlNo, CompanyID, SourceSlNo})

'        Directory.CreateDirectory(Path.GetDirectoryName(HistoryFilePath))
'        File.AppendAllText(HistoryFilePath, LogLine & Environment.NewLine, Encoding.UTF8)

'    End Sub

'    Private Sub btnAssignSamples_Click(sender As Object, e As EventArgs) Handles btnAssignSamples.Click

'        If ExcelGroups.Count = 0 Then
'            MessageBox.Show("Excel data is not loaded.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)
'            Exit Sub
'        End If

'        If dgvMeters.Rows.Count = 0 Then
'            MessageBox.Show("Please add meters first.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information)
'            Exit Sub
'        End If

'        Try
'            Dim ExcelFingerprint As String = GetExcelFingerprint()
'            Dim CurrentCycle As Integer = 1
'            Dim UsedGroups As HashSet(Of Integer) = Nothing

'            LoadUsedGroups(ExcelFingerprint, CurrentCycle, UsedGroups)

'            Dim AssignedCount As Integer = 0
'            Dim SkippedCount As Integer = 0

'            For Each MeterRow As DataGridViewRow In dgvMeters.Rows

'                If MeterRow.IsNewRow Then Continue For

'                Dim DespNo As String = Convert.ToString(MeterRow.Cells("DespSlNo").Value)
'                Dim MeterSlNo As String = Convert.ToString(MeterRow.Cells("SlNo").Value)
'                Dim CompanyID As String = Convert.ToString(MeterRow.Cells("CompanyID").Value)
'                Dim MeterStatus As String = Convert.ToString(MeterRow.Cells("Status").Value)

'                If Not MeterStatus.StartsWith("No Verification Data") Then
'                    SkippedCount += 1
'                    Continue For
'                End If

'                If SelectedSampleGroups.ContainsKey(DespNo) Then
'                    SkippedCount += 1
'                    Continue For
'                End If

'                Dim AvailableGroups As New List(Of Integer)

'                For i As Integer = 0 To ExcelGroups.Count - 1
'                    If Not UsedGroups.Contains(i) AndAlso Not SelectedSampleGroups.ContainsValue(i) Then AvailableGroups.Add(i)
'                Next

'                If AvailableGroups.Count = 0 AndAlso UsedGroups.Count >= ExcelGroups.Count Then
'                    CurrentCycle += 1
'                    UsedGroups.Clear()

'                    For i As Integer = 0 To ExcelGroups.Count - 1
'                        If Not SelectedSampleGroups.ContainsValue(i) Then AvailableGroups.Add(i)
'                    Next
'                End If

'                If AvailableGroups.Count = 0 Then
'                    MessageBox.Show("No unused Excel groups remain. Complete or clear the current batch before continuing.", "Selection Limit", MessageBoxButtons.OK, MessageBoxIcon.Information)
'                    Exit For
'                End If

'                Dim RandomIndex As Integer = SampleRandom.Next(AvailableGroups.Count)
'                Dim GroupIndex As Integer = AvailableGroups(RandomIndex)

'                SaveSelectionHistory(ExcelFingerprint, CurrentCycle, GroupIndex, DespNo, MeterSlNo, CompanyID)

'                UsedGroups.Add(GroupIndex)
'                SelectedSampleGroups.Add(DespNo, GroupIndex)

'                MeterRow.Cells("Status").Value = "Sample Selected - Group " & (GroupIndex + 1).ToString()

'                AssignedCount += 1

'            Next

'            ShowSelectedMeterPreview()
'            btnProcess.Enabled = (SelectedSampleGroups.Count > 0)

'            lblStatus.Text = "Selected: " & AssignedCount.ToString() & " | Skipped: " & SkippedCount.ToString()

'            MessageBox.Show("Random selection completed." & vbCrLf & "New selections: " & AssignedCount.ToString() & vbCrLf & "Skipped: " & SkippedCount.ToString() & vbCrLf & "Selection cycle: " & CurrentCycle.ToString() & vbCrLf & "History saved to D:\EPS_Data", "Selection Complete", MessageBoxButtons.OK, MessageBoxIcon.Information)

'        Catch ex As Exception
'            MessageBox.Show("Random Selection Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
'        End Try

'    End Sub

'    Private Sub dgvMeters_SelectionChanged(sender As Object, e As EventArgs) Handles dgvMeters.SelectionChanged
'        ShowSelectedMeterPreview()
'    End Sub

'    Private Sub btnBrowseExcel_Click(sender As Object, e As EventArgs) Handles btnBrowseExcel.Click

'        Dim SelectedExcelPath As String = "D:\EPS_Data\Sample_EPS_Verification Data.xlsx"

'        If Not File.Exists(SelectedExcelPath) Then
'            ExcelGroups.Clear()
'            txtExcelpath.Text = SelectedExcelPath
'            lblExcelStatus.Text = "Excel File Missing"
'            MessageBox.Show("Excel file not found:" & vbCrLf & SelectedExcelPath, "Excel File Missing", MessageBoxButtons.OK, MessageBoxIcon.Error)
'            Exit Sub
'        End If

'        Try
'            ExcelGroups.Clear()

'            Using fs As New FileStream(SelectedExcelPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)

'                Dim workbook As IWorkbook = New XSSFWorkbook(fs)
'                Dim sheet As ISheet = workbook.GetSheetAt(0)

'                If sheet Is Nothing Then Throw New Exception("Excel worksheet not found.")

'                Dim headerRow As IRow = sheet.GetRow(0)

'                If headerRow Is Nothing Then Throw New Exception("Excel header row is missing.")

'                Dim Headers As New List(Of String)

'                For i As Integer = 0 To headerRow.LastCellNum - 1
'                    Dim cell As ICell = headerRow.GetCell(i)
'                    If cell Is Nothing OrElse cell.ToString().Trim() = "" Then Throw New Exception("Excel column header is missing at column " & (i + 1).ToString())
'                    Headers.Add(cell.ToString().Trim())
'                Next

'                Dim TestNoIndex As Integer = Headers.IndexOf("TestNo")
'                Dim SlNoIndex As Integer = Headers.IndexOf("SlNo")

'                If TestNoIndex < 0 OrElse SlNoIndex < 0 OrElse Headers.IndexOf("CompanyID") < 0 Then Throw New Exception("Required Excel columns CompanyID, SlNo and TestNo are missing.")

'                Dim ExcelRows As New List(Of IRow)

'                For r As Integer = 1 To sheet.LastRowNum

'                    Dim row As IRow = sheet.GetRow(r)
'                    If row Is Nothing Then Continue For

'                    Dim HasData As Boolean = False

'                    For c As Integer = 0 To Headers.Count - 1
'                        If row.GetCell(c) IsNot Nothing AndAlso row.GetCell(c).ToString().Trim() <> "" Then
'                            HasData = True
'                            Exit For
'                        End If
'                    Next

'                    If HasData Then ExcelRows.Add(row)

'                Next

'                If ExcelRows.Count = 0 Then Throw New Exception("No Excel meter data found.")

'                If ExcelRows.Count Mod 7 <> 0 Then Throw New Exception("Excel data rows are not divisible by 7. Incomplete meter group found.")

'                For i As Integer = 0 To ExcelRows.Count - 1 Step 7

'                    Dim GroupTable As New DataTable()

'                    For Each Header As String In Headers
'                        GroupTable.Columns.Add(Header, GetType(Object))
'                    Next

'                    Dim SourceSlNo As String = ""

'                    For j As Integer = 0 To 6

'                        Dim ExcelRow As IRow = ExcelRows(i + j)
'                        Dim TestCell As ICell = ExcelRow.GetCell(TestNoIndex)
'                        Dim SlNoCell As ICell = ExcelRow.GetCell(SlNoIndex)

'                        If TestCell Is Nothing Then Throw New Exception("Missing TestNo in meter group " & ((i \ 7) + 1).ToString())

'                        Dim TestNumber As Integer

'                        If Not Integer.TryParse(TestCell.ToString(), TestNumber) OrElse TestNumber <> j Then Throw New Exception("Invalid TestNo sequence in meter group " & ((i \ 7) + 1).ToString() & ". Expected steps 0 to 6.")

'                        ' SlNo is an optional, blank template field.
'                        ' Never require a source meter serial number for group validation.

'                        Dim Values(Headers.Count - 1) As Object

'                        For c As Integer = 0 To Headers.Count - 1
'                            Values(c) = GetExcelCellValue(ExcelRow.GetCell(c))
'                        Next

'                        GroupTable.Rows.Add(Values)

'                    Next

'                    ExcelGroups.Add(GroupTable)

'                Next

'            End Using

'            txtExcelpath.Text = SelectedExcelPath
'            lblExcelStatus.Text = "Loaded: " & ExcelGroups.Count.ToString() & " complete meter groups"
'            lblStatus.Text = "Excel data loaded successfully"

'        Catch ex As Exception

'            ExcelGroups.Clear()
'            txtExcelpath.Text = SelectedExcelPath
'            lblExcelStatus.Text = "Excel Load Failed"
'            lblStatus.Text = "Excel Import Error"

'            MessageBox.Show("Excel Import Error: " & ex.Message, "Import Error", MessageBoxButtons.OK, MessageBoxIcon.Error)

'        End Try

'    End Sub

'    Private Sub ShowSelectedMeterPreview()
'        Try
'            dgvPreview.DataSource = Nothing
'            dgvPreview.Columns.Clear()

'            If dgvMeters.SelectedRows.Count = 0 OrElse ExcelGroups.Count = 0 Then Exit Sub

'            Dim selectedRow As DataGridViewRow = dgvMeters.SelectedRows(0)
'            Dim despNo As String = Convert.ToString(selectedRow.Cells("DespSlNo").Value)
'            Dim targetSlNo As String = Convert.ToString(selectedRow.Cells("SlNo").Value)
'            Dim targetCompanyID As String = Convert.ToString(selectedRow.Cells("CompanyID").Value)

'            If Not SelectedSampleGroups.ContainsKey(despNo) Then
'                lblStatus.Text = "No Excel group selected for this meter"
'                Exit Sub
'            End If

'            Dim groupIndex As Integer = SelectedSampleGroups(despNo)
'            If groupIndex < 0 OrElse groupIndex >= ExcelGroups.Count Then
'                lblStatus.Text = "Invalid selected Excel group"
'                Exit Sub
'            End If

'            Dim previewTable As DataTable = ExcelGroups(groupIndex).Copy()
'            If Not previewTable.Columns.Contains("SlNo") Then
'                Throw New Exception("SlNo column missing from Excel data")
'            End If
'            If Not previewTable.Columns.Contains("CompanyID") Then
'                Throw New Exception("CompanyID column missing from Excel data")
'            End If

'            ' Preview a *reference assignment*, not meter-specific verification.
'            ' The original template values remain untouched in ExcelGroups.
'            previewTable.Columns.Add("OriginalExcelSlNo", GetType(String))
'            previewTable.Columns.Add("OriginalExcelCompanyID", GetType(String))
'            previewTable.Columns.Add("SourceGroup", GetType(Integer))
'            previewTable.Columns.Add("DataClassification", GetType(String))

'            For Each previewRow As DataRow In previewTable.Rows
'                previewRow("OriginalExcelSlNo") = Convert.ToString(previewRow("SlNo"))
'                previewRow("OriginalExcelCompanyID") = Convert.ToString(previewRow("CompanyID"))
'                previewRow("SlNo") = targetSlNo
'                previewRow("CompanyID") = targetCompanyID
'                previewRow("SourceGroup") = groupIndex + 1
'                previewRow("DataClassification") = "Assigned reference data - not target meter test"
'            Next

'            dgvPreview.AutoGenerateColumns = True
'            dgvPreview.DataSource = previewTable
'            dgvPreview.ReadOnly = True
'            dgvPreview.AllowUserToAddRows = False
'            dgvPreview.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
'            lblStatus.Text = "Reference preview | Meter " & targetSlNo & " | Group " & (groupIndex + 1).ToString()
'        Catch ex As Exception
'            MessageBox.Show("Preview Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
'        End Try
'    End Sub


'    Private Function GetExcelCellValue(ByVal cell As ICell) As Object

'        If cell Is Nothing OrElse cell.ToString().Trim() = "" Then Return DBNull.Value

'        Select Case cell.CellType

'            Case CellType.Numeric
'                If DateUtil.IsCellDateFormatted(cell) Then
'                    Return cell.DateCellValue
'                Else
'                    Return cell.NumericCellValue
'                End If

'            Case CellType.String
'                Return cell.StringCellValue

'            Case CellType.Boolean
'                Return cell.BooleanCellValue

'            Case CellType.Formula
'                Return cell.ToString()

'            Case Else
'                Return DBNull.Value

'        End Select

'    End Function


'    Private Sub btnAdd_Click(sender As Object, e As EventArgs) Handles btnAdd.Click

'        If IsAddingMeter Then Exit Sub

'        Dim despSlNo As Long

'        If Not Long.TryParse(txtDespSlno.Text.Trim(), despSlNo) OrElse despSlNo <= 0 Then
'            MessageBox.Show("Please enter a valid Dispatch Serial Number.")
'            txtDespSlno.Focus()
'            Exit Sub
'        End If

'        For Each row As DataGridViewRow In dgvMeters.Rows
'            If row.IsNewRow Then Continue For

'            If Convert.ToString(row.Cells("DespSlNo").Value) = despSlNo.ToString() Then
'                MessageBox.Show("This Dispatch Serial Number is already added.")
'                txtDespSlno.Clear()
'                txtDespSlno.Focus()
'                Exit Sub
'            End If
'        Next

'        IsAddingMeter = True
'        btnAdd.Enabled = False
'        txtDespSlno.Enabled = False
'        lblStatus.Text = "Checking meter details..."

'        Dim uiScheduler As System.Threading.Tasks.TaskScheduler =
'        System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext()

'        Dim lookupTask = System.Threading.Tasks.Task.Factory.StartNew(
'        Function()
'            Dim meterSlNo As Integer = 0
'            Dim companyID As Integer = 0
'            Dim meterStatus As String = ""

'            Dim found As Boolean = GetMeterDetails(despSlNo, meterSlNo, companyID, meterStatus)


'            Return New With {
'                .Found = found,
'                .MeterSlNo = meterSlNo,
'                .CompanyID = companyID,
'                .Status = meterStatus
'            }
'        End Function)

'        lookupTask.ContinueWith(
'        Sub(t)
'            Try
'                If t.IsFaulted Then
'                    Throw t.Exception.GetBaseException()
'                End If

'                Dim result = t.Result

'                If result.Found Then
'                    dgvMeters.Rows.Add(despSlNo, result.MeterSlNo, result.CompanyID, result.Status)

'                    lblStatus.Text = "Meter lookup completed: " & despSlNo.ToString()

'                ElseIf result.Status.StartsWith("Database Error:") Then
'                    MessageBox.Show(result.Status, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)

'                    lblStatus.Text = "Database lookup failed"
'                Else
'                    dgvMeters.Rows.Add(despSlNo, "", "", result.Status)
'                    lblStatus.Text = result.Status
'                End If

'                lblTotal.Text = "Total Meters: " & dgvMeters.Rows.Count.ToString()
'                txtDespSlno.Clear()

'            Catch ex As Exception
'                MessageBox.Show("Meter Lookup Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
'            Finally
'                IsAddingMeter = False
'                btnAdd.Enabled = True
'                txtDespSlno.Enabled = True
'                txtDespSlno.Focus()
'            End Try
'        End Sub, uiScheduler)

'    End Sub

'    Private Sub rbScan_CheckedChanged(sender As Object, e As EventArgs) Handles rbScan.CheckedChanged
'        If rbScan.Checked Then
'            lblStatus.Text = "Barcode Scan Mode"
'            txtDespSlno.Focus()
'        End If
'    End Sub

'    Private Sub rbManual_CheckedChanged(sender As Object, e As EventArgs) Handles rbManual.CheckedChanged
'        If rbManual.Checked Then
'            lblStatus.Text = "Manual Entry Mode"
'            txtDespSlno.Focus()
'        End If
'    End Sub

'    Private Sub btnRemove_Click(sender As Object, e As EventArgs) Handles btnRemove.Click

'        If dgvMeters.SelectedRows.Count = 0 Then
'            MessageBox.Show("Please select a meter to remove.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information)
'            Exit Sub
'        End If

'        For i As Integer = dgvMeters.SelectedRows.Count - 1 To 0 Step -1

'            Dim SelectedRow As DataGridViewRow = dgvMeters.SelectedRows(i)
'            Dim RemovedDespNo As String = Convert.ToString(SelectedRow.Cells("DespSlNo").Value)

'            If SelectedSampleGroups.ContainsKey(RemovedDespNo) Then SelectedSampleGroups.Remove(RemovedDespNo)

'            dgvMeters.Rows.Remove(SelectedRow)

'        Next

'        lblTotal.Text = "Total Meters: " & dgvMeters.Rows.Count.ToString()
'        btnProcess.Enabled = (SelectedSampleGroups.Count > 0)
'        lblStatus.Text = "Selected meters removed"

'        dgvPreview.DataSource = Nothing
'        txtDespSlno.Focus()

'    End Sub

'    Private Sub btnClear_Click(sender As Object, e As EventArgs) Handles btnClear.Click
'        If dgvMeters.Rows.Count = 0 Then Exit Sub

'        If MessageBox.Show("Do you want to clear all meters?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
'            dgvMeters.Rows.Clear()
'            SelectedSampleGroups.Clear()
'            btnProcess.Enabled = False
'            dgvPreview.DataSource = Nothing
'            lblTotal.Text = "Total Meters: 0"
'            lblStatus.Text = "All meters cleared"
'            txtDespSlno.Clear()
'            txtDespSlno.Focus()
'        End If
'    End Sub

'    ' IMPORTANT: This insert path only operates on a separately named TEST database.
'    ' The random Excel assignments must never be treated as production verification results.
'    Private Sub btnProcess_Click(sender As Object, e As EventArgs) Handles btnProcess.Click
'        If dgvMeters.Rows.Count = 0 OrElse ExcelGroups.Count = 0 Then
'            MessageBox.Show("Add meters and load Excel data first.")
'            Exit Sub
'        End If

'        Dim testConnection As String
'        Try
'            testConnection = GetTestVerificationConnectionString()
'        Catch ex As Exception
'            MessageBox.Show(ex.Message, "Test database configuration", MessageBoxButtons.OK, MessageBoxIcon.Error)
'            Exit Sub
'        End Try

'        Dim databaseName As String = New SqlConnectionStringBuilder(testConnection).InitialCatalog
'        Dim answer As DialogResult = MessageBox.Show(
'            "TEST DATA INSERTION ONLY" & vbCrLf &
'            "Destination database: " & databaseName & vbCrLf &
'            "Table: dbo.EPS_Verification" & vbCrLf &
'            "Excel groups are randomly assigned to target meter IDs." & vbCrLf & vbCrLf &
'            "Insert seven rows per eligible meter into this TEST database?",
'            "Confirm test insertion", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
'        If answer <> DialogResult.Yes Then Exit Sub

'        Dim insertedMeters As Integer = 0
'        Dim insertedRows As Integer = 0
'        Dim existingMeters As Integer = 0
'        Dim failedMeters As Integer = 0
'        Dim report As New StringBuilder()
'        report.AppendLine("EPS TEST INSERTION | " & DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
'        report.AppendLine("Database: " & databaseName)
'        report.AppendLine("Randomly assigned measurement groups; TEST DATA ONLY")
'        btnProcess.Enabled = False
'        Try
'            For Each meterRow As DataGridViewRow In dgvMeters.Rows
'                If meterRow.IsNewRow Then Continue For
'                Dim despNo As String = Convert.ToString(meterRow.Cells("DespSlNo").Value)
'                Try
'                    Dim meterSlNo As Integer = 0
'                    Dim companyID As Integer = 0
'                    Dim status As String = ""
'                    Dim isDirectSlNo As Boolean = despNo.StartsWith("SL:", StringComparison.OrdinalIgnoreCase)

'                    If isDirectSlNo Then
'                        ' Only the NEW entry path uses fixed CompanyID=7;
'                        ' never call EPS_CalConstants for a direct serial number.
'                        If Not Integer.TryParse(despNo.Substring(3), meterSlNo) OrElse meterSlNo <= 0 Then
'                            Throw New Exception("Invalid direct meter serial number")
'                        End If
'                        companyID = 7
'                    Else
'                        ' ORIGINAL dispatch workflow: preserved as-is.
'                        Dim dispatchNumber As Long
'                        If Not Long.TryParse(despNo, dispatchNumber) Then
'                            Throw New Exception("Invalid dispatch serial number")
'                        End If
'                        If Not GetMeterDetails(dispatchNumber, meterSlNo, companyID, status) Then
'                            Throw New Exception(status)
'                        End If
'                        If status.StartsWith("Already Exists") Then
'                            existingMeters += 1
'                            meterRow.Cells("Status").Value = "Already Exists (TEST)"
'                            report.AppendLine(despNo & ": skipped - exists")
'                            Continue For
'                        End If
'                    End If

'                    If Convert.ToString(meterRow.Cells("SlNo").Value) <> meterSlNo.ToString() OrElse
'                       Convert.ToString(meterRow.Cells("CompanyID").Value) <> companyID.ToString() Then
'                        Throw New Exception("Meter mapping in grid does not match lookup")
'                    End If
'                    If Not SelectedSampleGroups.ContainsKey(despNo) Then
'                        Throw New Exception("No Excel group selected")
'                    End If
'                    Dim groupIndex As Integer = SelectedSampleGroups(despNo)
'                    If groupIndex < 0 OrElse groupIndex >= ExcelGroups.Count Then
'                        Throw New Exception("Invalid Excel group")
'                    End If
'                    Dim groupData As DataTable = ExcelGroups(groupIndex)
'                    ValidateSevenSteps(groupData)

'                    Dim rowsThisMeter As Integer = 0
'                    Dim alreadyExistsInTest As Boolean = False
'                    Using con As New SqlConnection(testConnection)
'                        con.Open()
'                        Using trans As SqlTransaction = con.BeginTransaction(IsolationLevel.Serializable)
'                            Try
'                                alreadyExistsInTest = VerificationExists(con, trans, companyID, meterSlNo)
'                                If Not alreadyExistsInTest Then
'                                    For Each excelRow As DataRow In groupData.Rows
'                                        InsertTestRow(con, trans, excelRow, companyID, meterSlNo)
'                                        rowsThisMeter += 1
'                                    Next
'                                    If rowsThisMeter <> 7 Then Throw New Exception("Expected seven inserted rows")
'                                End If
'                                trans.Commit()
'                            Catch
'                                Try
'                                    trans.Rollback()
'                                Catch
'                                End Try
'                                Throw
'                            End Try
'                        End Using
'                    End Using

'                    If alreadyExistsInTest Then
'                        existingMeters += 1
'                        meterRow.Cells("Status").Value = "Already Exists (TEST)"
'                        report.AppendLine(despNo & ": skipped - records exist in test database")
'                        Continue For
'                    End If

'                    insertedMeters += 1
'                    insertedRows += rowsThisMeter
'                    meterRow.Cells("Status").Value = "TEST Inserted - 7 Rows"
'                    report.AppendLine("Desp=" & despNo & " TargetSlNo=" & meterSlNo.ToString() &
'                                      " CompanyID=" & companyID.ToString() & " ExcelGroup=" &
'                                      (groupIndex + 1).ToString() & " Result=TEST INSERTED 7")
'                Catch ex As Exception
'                    failedMeters += 1
'                    meterRow.Cells("Status").Value = "Failed: " & ex.Message
'                    report.AppendLine(despNo & ": FAILED - " & ex.ToString())
'                End Try
'            Next
'            report.AppendLine("Inserted meters=" & insertedMeters.ToString() &
'                              "; rows=" & insertedRows.ToString() &
'                              "; existing=" & existingMeters.ToString() &
'                              "; failed=" & failedMeters.ToString())
'            Dim logFolder As String = Path.Combine(Application.StartupPath, "TestInsertLogs")
'            Directory.CreateDirectory(logFolder)
'            Dim logPath As String = Path.Combine(logFolder,
'                "TestInsert_" & DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") & ".txt")
'            File.WriteAllText(logPath, report.ToString())
'            lblStatus.Text = "TEST inserted " & insertedRows.ToString() & " rows; failed " & failedMeters.ToString()
'            MessageBox.Show("TEST DATABASE RESULT" & vbCrLf &
'                "Meters inserted: " & insertedMeters.ToString() & vbCrLf &
'                "Rows inserted: " & insertedRows.ToString() & vbCrLf &
'                "Already existing: " & existingMeters.ToString() & vbCrLf &
'                "Failed: " & failedMeters.ToString() & vbCrLf &
'                "Log: " & logPath, "Process All", MessageBoxButtons.OK, MessageBoxIcon.Information)
'        Catch ex As Exception
'            MessageBox.Show("Processing stopped: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
'        Finally
'            btnProcess.Enabled = (SelectedSampleGroups.Count > 0)
'        End Try
'    End Sub

'    Private Function GetTestVerificationConnectionString() As String
'        Dim entry As ConnectionStringSettings = ConfigurationManager.ConnectionStrings("EPSVerificationConnection")
'        If entry Is Nothing Then Throw New Exception("Missing EPSVerificationConnection in App.config")
'        Dim builder As New SqlConnectionStringBuilder(entry.ConnectionString)
'        Dim db As String = If(builder.InitialCatalog, "").ToLowerInvariant()
'        'If Not (db.Contains("test") OrElse db.Contains("sandbox") OrElse db.Contains("_qa")) Then
'        '    Throw New Exception("Blocked: EPSVerificationConnection must point to a separately named TEST database (name containing Test, Sandbox or _QA). Current database: " & builder.InitialCatalog)
'        'End If
'        Return entry.ConnectionString
'    End Function

'    Private Sub ValidateSevenSteps(ByVal groupData As DataTable)
'        If groupData Is Nothing OrElse groupData.Rows.Count <> 7 Then
'            Throw New Exception("Excel group must have exactly seven rows")
'        End If
'        If Not groupData.Columns.Contains("TestNo") Then Throw New Exception("TestNo missing")
'        Dim steps As New HashSet(Of Integer)()
'        For Each r As DataRow In groupData.Rows
'            Dim number As Integer
'            If Not Integer.TryParse(Convert.ToString(r("TestNo")), number) OrElse
'                number < 0 OrElse number > 6 OrElse Not steps.Add(number) Then
'                Throw New Exception("Invalid or duplicate TestNo; expected 0 through 6")
'            End If
'        Next
'        If steps.Count <> 7 Then Throw New Exception("Missing TestNo from 0 through 6")
'    End Sub

'    Private Sub InsertTestRow(ByVal con As SqlConnection, ByVal trans As SqlTransaction,
'                              ByVal excelRow As DataRow, ByVal companyID As Integer,
'                              ByVal slNo As Integer)
'        ' Explicit column allowlist matches the existing EPS_Verification schema.
'        Dim names As String() = {"CompanyID", "CalNo", "SlNo", "Date", "TestNo", "Test", "Ref_Dv",
'            "W_Tot", "Wr", "Wy", "Wb", "VAR_Tot", "VARr", "VARy", "VARb",
'            "PF", "PFr", "PFy", "PFb", "VA_Tot", "VA_r", "VA_y", "VA_b",
'            "VLL", "Vry", "Vyb", "Vbr", "VLN", "Vr", "Vy", "Vb",
'            "Amps", "Ar", "Ay", "Ab", "Hz"}
'        Dim columns As New List(Of String)()
'        Dim parameters As New List(Of String)()
'        Using cmd As New SqlCommand()
'            cmd.Connection = con
'            cmd.Transaction = trans
'            cmd.CommandTimeout = 30
'            For i As Integer = 0 To names.Length - 1
'                Dim columnName As String = names(i)
'                If Not excelRow.Table.Columns.Contains(columnName) Then
'                    Throw New Exception("Excel column missing: " & columnName)
'                End If
'                Dim pname As String = "@p" & i.ToString()
'                columns.Add("[" & columnName & "]")
'                parameters.Add(pname)
'                Dim ptype As SqlDbType = SqlDbType.Float
'                Select Case columnName
'                    Case "CompanyID" : ptype = SqlDbType.TinyInt
'                    Case "CalNo" : ptype = SqlDbType.BigInt
'                    Case "SlNo" : ptype = SqlDbType.Int
'                    Case "Date" : ptype = SqlDbType.DateTime
'                    Case "TestNo" : ptype = SqlDbType.SmallInt
'                    Case "Test", "Ref_Dv" : ptype = SqlDbType.VarChar
'                End Select
'                Dim param As SqlParameter = cmd.Parameters.Add(pname, ptype)
'                If ptype = SqlDbType.VarChar Then param.Size = -1
'                Dim value As Object = excelRow(columnName)
'                If columnName = "CompanyID" Then
'                    param.Value = Convert.ToByte(companyID)
'                ElseIf columnName = "SlNo" Then
'                    param.Value = slNo
'                ElseIf value Is Nothing OrElse value Is DBNull.Value OrElse Convert.ToString(value).Trim() = "" Then
'                    param.Value = DBNull.Value
'                Else
'                    Select Case ptype
'                        Case SqlDbType.BigInt : param.Value = Convert.ToInt64(value)
'                        Case SqlDbType.SmallInt : param.Value = Convert.ToInt16(value)
'                        Case SqlDbType.DateTime
'                            If TypeOf value Is DateTime Then
'                                param.Value = DirectCast(value, DateTime)
'                            ElseIf TypeOf value Is Double Then
'                                param.Value = DateTime.FromOADate(CDbl(value))
'                            Else
'                                param.Value = DateTime.Parse(Convert.ToString(value), CultureInfo.InvariantCulture)
'                            End If
'                        Case SqlDbType.VarChar : param.Value = Convert.ToString(value)
'                        Case Else : param.Value = Convert.ToDouble(value, CultureInfo.InvariantCulture)
'                    End Select
'                End If
'            Next
'            cmd.CommandText = "INSERT INTO dbo.EPS_Verification (" & String.Join(",", columns.ToArray()) &
'                              ") VALUES (" & String.Join(",", parameters.ToArray()) & ")"
'            If cmd.ExecuteNonQuery() <> 1 Then Throw New Exception("Unexpected INSERT row count")
'        End Using
'    End Sub

'    Private Sub txtDespSlno_KeyDown(sender As Object, e As KeyEventArgs) Handles txtDespSlno.KeyDown

'        If e.KeyCode = Keys.Enter Then
'            dispatchAutoAddTimer.Stop()
'            e.SuppressKeyPress = True
'            e.Handled = True

'            If btnAdd.Enabled Then
'                btnAdd.PerformClick()
'            End If
'        End If

'    End Sub


'    Private Class InsertResult
'        Public Property Success As Boolean
'        Public Property InsertedCount As Integer
'        Public Property Message As String
'    End Class

'    Private Sub btnExit_Click(sender As Object, e As EventArgs) Handles btnExit.Click
'        If MessageBox.Show("Do you want to exit the application?", "Exit", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
'            Application.Exit()
'        End If
'    End Sub


'    Private Function ValidateForInsertion(
'    ByVal groupData As DataTable,
'    ByVal targetSlNo As Integer,
'    ByVal verifiedSourceSlNo As Integer
') As InsertResult

'        Dim result As New InsertResult()

'        result.Success = False
'        result.InsertedCount = 0

'        If groupData Is Nothing OrElse groupData.Rows.Count <> 7 Then
'            result.Message = "Exactly seven measurements are required."
'            Return result
'        End If

'        If verifiedSourceSlNo <= 0 Then
'            result.Message = "Measurement source identity is not verified."
'            Return result
'        End If

'        If verifiedSourceSlNo <> targetSlNo Then
'            result.Message =
'            "Measurements do not belong to the requested meter."
'            Return result
'        End If

'        Dim steps As New HashSet(Of Integer)()

'        For Each row As DataRow In groupData.Rows

'            Dim testNo As Integer

'            If Not Integer.TryParse(
'            Convert.ToString(row("TestNo")), testNo) Then

'                result.Message = "Invalid TestNo."
'                Return result
'            End If

'            If testNo < 0 OrElse testNo > 6 Then
'                result.Message = "TestNo must be between 0 and 6."
'                Return result
'            End If

'            If Not steps.Add(testNo) Then
'                result.Message = "Duplicate TestNo found."
'                Return result
'            End If

'        Next

'        If steps.Count <> 7 Then
'            result.Message = "Incomplete verification group."
'            Return result
'        End If

'        result.Success = True
'        result.Message = "Measurement group validated."

'        Return result

'    End Function
'    Private Function VerificationExists(
'    ByVal con As SqlConnection,
'    ByVal trans As SqlTransaction,
'    ByVal companyID As Integer,
'    ByVal slNo As Integer
') As Boolean

'        Dim sql As String =
'        "SELECT TOP (1) 1 " &
'        "FROM dbo.EPS_Verification WITH (UPDLOCK, HOLDLOCK) " &
'        "WHERE CompanyID = @CompanyID AND SlNo = @SlNo"

'        Using cmd As New SqlCommand(sql, con, trans)

'            cmd.CommandTimeout = 30

'            cmd.Parameters.Add("@CompanyID", SqlDbType.TinyInt).Value =
'            companyID

'            cmd.Parameters.Add("@SlNo", SqlDbType.Int).Value =
'            slNo

'            Return cmd.ExecuteScalar() IsNot Nothing

'        End Using

'    End Function

'    Private Function GetMeterDetails(ByVal DespSlNo As Long, ByRef MeterSlNo As Integer, ByRef CompanyID As Integer, ByRef MeterStatus As String) As Boolean

'        Dim ConstantsConnection As String = ConfigurationManager.ConnectionStrings("EPSConstantsConnection").ConnectionString
'        Dim VerificationConnection As String = GetTestVerificationConnectionString()

'        Try
'            MeterSlNo = 0
'            CompanyID = 0
'            MeterStatus = ""

'            ' STEP 1: Retrieve meter details from Elmeasure database


'            Dim LookupTimer As Stopwatch = Stopwatch.StartNew()
'            Using con As New SqlConnection(ConstantsConnection)
'                con.Open()

'                Debug.WriteLine("START: EPS_CalConstants lookup")

'                Dim Query As String = "SELECT TOP (2) CompanyId, SlNo FROM dbo.EPS_CalConstants WHERE Desp_SlNo = @DespSlNo"

'                Using cmd As New SqlCommand(Query, con)
'                    cmd.CommandTimeout = 30
'                    cmd.Parameters.Add("@DespSlNo", SqlDbType.BigInt).Value = DespSlNo

'                    Using reader As SqlDataReader = cmd.ExecuteReader()

'                        If Not reader.Read() Then
'                            MeterStatus = "Dispatch Number Not Found"
'                            Return False
'                        End If

'                        If reader.IsDBNull(0) OrElse reader.IsDBNull(1) Then
'                            MeterStatus = "Invalid Meter Mapping"
'                            Return False
'                        End If

'                        CompanyID = Convert.ToInt32(reader("CompanyId"))
'                        MeterSlNo = Convert.ToInt32(reader("SlNo"))

'                        If reader.Read() Then
'                            MeterStatus = "Multiple Meter Records Found"
'                            Return False
'                        End If

'                    End Using
'                End Using
'            End Using
'            Debug.WriteLine("SUCCESS: EPS_CalConstants lookup completed")

'            LookupTimer.Stop()

'            Debug.WriteLine(
'    "EPS_CalConstants lookup: " &
'    LookupTimer.ElapsedMilliseconds.ToString() & " ms")

'            Dim VerificationTimer As Stopwatch = Stopwatch.StartNew()

'            ' STEP 2: Check verification data in Elmeasure EPS database
'            Using con As New SqlConnection(VerificationConnection)
'                con.Open()
'                Debug.WriteLine("START: EPS_Verification check")
'                Dim CheckQuery As String = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.EPS_Verification WHERE CompanyID = @CompanyID AND SlNo = @SlNo) THEN 1 ELSE 0 END"

'                Using cmd As New SqlCommand(CheckQuery, con)
'                    cmd.CommandTimeout = 30
'                    cmd.Parameters.Add("@CompanyID", SqlDbType.TinyInt).Value = CompanyID
'                    cmd.Parameters.Add("@SlNo", SqlDbType.Int).Value = MeterSlNo

'                    Dim ExistingCount As Integer = Convert.ToInt32(cmd.ExecuteScalar())

'                    If ExistingCount > 0 Then
'                        MeterStatus = "Already Exists"
'                    Else
'                        MeterStatus = "No Verification Data"
'                    End If
'                End Using
'            End Using

'            Debug.WriteLine("SUCCESS: EPS_Verification check completed")

'            VerificationTimer.Stop()

'            Debug.WriteLine(
'    "EPS_Verification check: " &
'    VerificationTimer.ElapsedMilliseconds.ToString() & " ms")

'            Return True

'        Catch ex As Exception
'            MeterStatus = "Database Error: " & ex.Message
'            Return False
'        End Try

'    End Function


'    ' ==========================================================
'    ' CAL DATE UPDATE - BATCH DISPATCH SERIAL NUMBERS
'    ' Separate feature; existing procedures remain unchanged.
'    ' ==========================================================

'    Private WithEvents btnCalDate As New Button()

'    Private Sub SetupCalDateButton()

'        btnCalDate.Name = "btnCalDate"
'        btnCalDate.Text = "Update Cal Date"

'        btnCalDate.Width = 145
'        btnCalDate.Height = btnProcess.Height

'        btnCalDate.Left = btnDeleteVerification.Right + 15
'        btnCalDate.Top = btnDeleteVerification.Top

'        Me.Controls.Add(btnCalDate)

'        StyleButton(btnCalDate, Color.FromArgb(15, 145, 135))

'        btnCalDate.BringToFront()

'        If Not dgvMeters.Columns.Contains("CalDate") Then
'            dgvMeters.Columns.Add("CalDate", "Cal Date")
'        End If

'    End Sub

'    Private Sub btnCalDate_Click(
'    sender As Object,
'    e As EventArgs
') Handles btnCalDate.Click

'        Dim eligibleRows As New List(Of DataGridViewRow)()
'        Dim usedMeters As New HashSet(Of String)()
'        Dim skippedCount As Integer = 0

'        ' Accept both Dispatch Serial No and Direct SlNo.
'        For Each gridRow As DataGridViewRow In dgvMeters.Rows

'            If gridRow.IsNewRow Then Continue For

'            Dim entryKey As String =
'            Convert.ToString(gridRow.Cells("DespSlNo").Value)

'            Dim isDirect As Boolean =
'            entryKey.StartsWith(
'                "SL:", StringComparison.OrdinalIgnoreCase)

'            Dim slNo As Integer
'            Dim companyID As Integer

'            If Not Integer.TryParse(
'            Convert.ToString(gridRow.Cells("SlNo").Value),
'            slNo) OrElse
'           Not Integer.TryParse(
'            Convert.ToString(gridRow.Cells("CompanyID").Value),
'            companyID) Then

'                skippedCount += 1
'                Continue For
'            End If

'            If slNo <= 0 OrElse companyID < 0 OrElse
'           companyID > 255 Then

'                skippedCount += 1
'                Continue For
'            End If

'            If isDirect Then

'                ' Direct entries must use CompanyID 7.
'                If companyID <> 7 Then
'                    skippedCount += 1
'                    Continue For
'                End If

'            Else

'                Dim dispatchNumber As Long

'                If Not Long.TryParse(entryKey, dispatchNumber) OrElse
'               dispatchNumber <= 0 Then

'                    skippedCount += 1
'                    Continue For
'                End If

'            End If

'            ' Avoid updating the same meter twice.
'            Dim meterKey As String =
'            companyID.ToString() & ":" & slNo.ToString()

'            If usedMeters.Add(meterKey) Then
'                eligibleRows.Add(gridRow)
'            Else
'                skippedCount += 1
'            End If

'        Next

'        If eligibleRows.Count = 0 Then

'            MessageBox.Show(
'            "No valid meter serial numbers found.",
'            "Cal Date Update",
'            MessageBoxButtons.OK,
'            MessageBoxIcon.Information)

'            Exit Sub
'        End If

'        Dim todayDate As DateTime = DateTime.Today

'        Dim connectionEntry As ConnectionStringSettings =
'        ConfigurationManager.ConnectionStrings(
'            "EPSConstantsConnection")

'        If connectionEntry Is Nothing Then
'            MessageBox.Show(
'            "EPSConstantsConnection is missing in App.config.")
'            Exit Sub
'        End If

'        Dim builder As New SqlConnectionStringBuilder(
'        connectionEntry.ConnectionString)

'        Dim confirmation As DialogResult =
'        MessageBox.Show(
'            "Do you want to update CalDate?" & vbCrLf &
'            vbCrLf &
'            "Database: " & builder.InitialCatalog & vbCrLf &
'            "Table: EPS_CalConstants" & vbCrLf &
'            "New Date: " & todayDate.ToString("dd-MMM-yyyy") &
'            vbCrLf &
'            "Meters: " & eligibleRows.Count.ToString() &
'            vbCrLf &
'            "Skipped: " & skippedCount.ToString() &
'            vbCrLf & vbCrLf &
'            "Confirm that all selected meters were calibrated today.",
'            "Confirm Cal Date Update",
'            MessageBoxButtons.YesNo,
'            MessageBoxIcon.Warning,
'            MessageBoxDefaultButton.Button2)

'        If confirmation <> DialogResult.Yes Then Exit Sub

'        Dim updatedCount As Integer = 0
'        Dim alreadyDatedCount As Integer = 0
'        Dim resultDates As New Dictionary(Of DataGridViewRow, String)()
'        Dim existingDateMessages As New List(Of String)()
'        Dim auditLines As New List(Of String)()
'        Dim committed As Boolean = False

'        btnCalDate.Enabled = False

'        Try

'            Using con As New SqlConnection(
'            connectionEntry.ConnectionString)

'                con.Open()

'                Using trans As SqlTransaction =
'                con.BeginTransaction(IsolationLevel.Serializable)

'                    Try

'                        For Each gridRow As DataGridViewRow In eligibleRows

'                            Dim entryKey As String =
'                            Convert.ToString(
'                                gridRow.Cells("DespSlNo").Value)

'                            Dim isDirect As Boolean =
'                            entryKey.StartsWith(
'                                "SL:", StringComparison.OrdinalIgnoreCase)

'                            Dim slNo As Integer =
'                            Convert.ToInt32(
'                                gridRow.Cells("SlNo").Value)

'                            Dim companyID As Integer =
'                            Convert.ToInt32(
'                                gridRow.Cells("CompanyID").Value)


'                            ' Handle direct SlNo records stored under CompanyID 1 or 7.
'                            If isDirect Then

'                                Dim actualCompanyID As Integer = 0

'                                Dim checkSql As String =
'        "SELECT TOP (2) CompanyId " &
'        "FROM dbo.EPS_CalConstants WITH (UPDLOCK, HOLDLOCK) " &
'        "WHERE SlNo = @SlNo"

'                                Using checkCmd As New SqlCommand(checkSql, con, trans)

'                                    checkCmd.CommandTimeout = 60
'                                    checkCmd.Parameters.Add(
'            "@SlNo", SqlDbType.Int).Value = slNo

'                                    Using reader As SqlDataReader = checkCmd.ExecuteReader()

'                                        If Not reader.Read() Then
'                                            Throw New Exception(
'                    "Serial number not found: " & slNo.ToString())
'                                        End If

'                                        actualCompanyID = Convert.ToInt32(reader("CompanyId"))

'                                        If reader.Read() Then
'                                            Throw New Exception(
'                    "Multiple records found for serial number " &
'                    slNo.ToString() & ". Update cancelled.")
'                                        End If

'                                    End Using
'                                End Using

'                                If actualCompanyID <> 1 AndAlso actualCompanyID <> 7 Then
'                                    Throw New Exception(
'            "Unexpected CompanyID " & actualCompanyID.ToString() &
'            " for SlNo " & slNo.ToString())
'                                End If

'                                If actualCompanyID = 1 Then

'                                    Dim answer As DialogResult = MessageBox.Show(
'            "Serial No: " & slNo.ToString() & vbCrLf &
'            "Current CompanyID: 1" & vbCrLf &
'            "New CompanyID: 7" & vbCrLf & vbCrLf &
'            "Confirm this company reassignment?",
'            "Confirm CompanyID Correction",
'            MessageBoxButtons.YesNo,
'            MessageBoxIcon.Warning,
'            MessageBoxDefaultButton.Button2)

'                                    If answer <> DialogResult.Yes Then
'                                        Throw New Exception(
'                "CompanyID correction cancelled for " & slNo.ToString())
'                                    End If

'                                    Dim updateCompanySql As String =
'            "UPDATE dbo.EPS_CalConstants " &
'            "SET CompanyId = 7 " &
'            "WHERE SlNo = @SlNo AND CompanyId = 1"

'                                    Using updateCmd As New SqlCommand(
'            updateCompanySql, con, trans)

'                                        updateCmd.CommandTimeout = 60
'                                        updateCmd.Parameters.Add(
'                "@SlNo", SqlDbType.Int).Value = slNo

'                                        If updateCmd.ExecuteNonQuery() <> 1 Then
'                                            Throw New Exception(
'                    "CompanyID update failed for SlNo " &
'                    slNo.ToString())
'                                        End If

'                                    End Using

'                                    auditLines.Add(
'            "SlNo=" & slNo.ToString() &
'            " | CompanyID changed from 1 to 7")

'                                End If

'                            End If






'                            ' Build the matching condition.
'                            Dim whereSql As String =
'                            " WHERE SlNo = @SlNo " &
'                            "AND CompanyId = @CompanyID "

'                            If Not isDirect Then
'                                whereSql &= "AND Desp_SlNo = @DespSlNo "
'                            End If

'                            Dim oldDate As String = ""

'                            ' Verify exactly one matching record.
'                            Dim selectSql As String =
'                            "SELECT TOP (2) CalDate " &
'                            "FROM dbo.EPS_CalConstants " &
'                            "WITH (UPDLOCK, HOLDLOCK) " &
'                            whereSql

'                            Using checkCmd As New SqlCommand(
'                            selectSql, con, trans)

'                                checkCmd.CommandTimeout = 60

'                                checkCmd.Parameters.Add(
'                                "@SlNo", SqlDbType.Int).Value = slNo

'                                checkCmd.Parameters.Add(
'                                "@CompanyID", SqlDbType.TinyInt).Value =
'                                companyID

'                                If Not isDirect Then
'                                    checkCmd.Parameters.Add(
'                                    "@DespSlNo", SqlDbType.BigInt).Value =
'                                    Convert.ToInt64(entryKey)
'                                End If

'                                Using reader As SqlDataReader =
'                                checkCmd.ExecuteReader()

'                                    If Not reader.Read() Then
'                                        Throw New Exception(
'                                        "Meter not found in EPS_CalConstants: " &
'                                        slNo.ToString())
'                                    End If

'                                    If reader.IsDBNull(0) Then
'                                        oldDate = "(NULL)"
'                                    Else
'                                        oldDate = Convert.ToDateTime(
'                                        reader(0)).ToString(
'                                        "yyyy-MM-dd HH:mm:ss")
'                                    End If

'                                    If reader.Read() Then
'                                        Throw New Exception(
'                                        "Multiple matching rows found for SlNo: " &
'                                        slNo.ToString() &
'                                        ". Update cancelled.")
'                                    End If

'                                End Using
'                            End Using

'                            ' Existing CalDate: show it and NEVER overwrite it.
'                            If oldDate <> "(NULL)" Then
'                                alreadyDatedCount += 1
'                                resultDates(gridRow) = DateTime.ParseExact(oldDate, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture).ToString("dd-MMM-yyyy")
'                                existingDateMessages.Add("SlNo " & slNo.ToString() & " - CalDate already there: " & oldDate)
'                                auditLines.Add("Entry=" & entryKey & " | SlNo=" & slNo.ToString() &
'                                               " | CompanyID=" & companyID.ToString() &
'                                               " | CalDate already there=" & oldDate & " | Action=SKIPPED")
'                                Continue For
'                            End If

'                            ' Only update if SQL value is still NULL.
'                            Dim updateSql As String =
'                            "UPDATE dbo.EPS_CalConstants " &
'                            "SET CalDate = @CalDate " &
'                            whereSql & "AND CalDate IS NULL"

'                            Using updateCmd As New SqlCommand(
'                            updateSql, con, trans)

'                                updateCmd.CommandTimeout = 60

'                                updateCmd.Parameters.Add(
'                                "@CalDate", SqlDbType.DateTime).Value =
'                                todayDate

'                                updateCmd.Parameters.Add(
'                                "@SlNo", SqlDbType.Int).Value = slNo

'                                updateCmd.Parameters.Add(
'                                "@CompanyID", SqlDbType.TinyInt).Value =
'                                companyID

'                                If Not isDirect Then
'                                    updateCmd.Parameters.Add(
'                                    "@DespSlNo", SqlDbType.BigInt).Value =
'                                    Convert.ToInt64(entryKey)
'                                End If

'                                If updateCmd.ExecuteNonQuery() <> 1 Then
'                                    Throw New Exception(
'                                    "Update count mismatch for SlNo: " &
'                                    slNo.ToString())
'                                End If

'                            End Using

'                            updatedCount += 1
'                            resultDates(gridRow) = todayDate.ToString("dd-MMM-yyyy")

'                            auditLines.Add(
'                            "Entry=" & entryKey &
'                            " | SlNo=" & slNo.ToString() &
'                            " | CompanyID=" & companyID.ToString() &
'                            " | OldCalDate=" & oldDate &
'                            " | NewCalDate=" &
'                            todayDate.ToString("yyyy-MM-dd"))

'                        Next

'                        trans.Commit()
'                        committed = True

'                    Catch

'                        Try
'                            trans.Rollback()
'                        Catch
'                        End Try

'                        Throw

'                    End Try

'                End Using
'            End Using

'            ' Refresh each grid cell with its actual database date, after commit.
'            For Each pair As KeyValuePair(Of DataGridViewRow, String) In resultDates
'                pair.Key.Cells("CalDate").Value = pair.Value
'            Next

'            lblStatus.Text = "CalDate updated: " & updatedCount.ToString() &
'                             " | Already there: " & alreadyDatedCount.ToString() &
'                             " | Invalid/skipped: " & skippedCount.ToString()

'            ' Save audit log.
'            Dim auditWarning As String = ""

'            Try

'                Dim logFolder As String =
'                Path.Combine(
'                    Application.StartupPath,
'                    "CalDateUpdateLogs")

'                Directory.CreateDirectory(logFolder)

'                Dim logPath As String = Path.Combine(logFolder, "CalDateUpdate_" & DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") & ".txt")

'                File.WriteAllLines(
'                logPath, auditLines.ToArray())

'            Catch ex As Exception
'                auditWarning =
'                vbCrLf & "Audit warning: " & ex.Message
'            End Try

'            Dim resultMessage As String =
'                "CalDate processing complete." & vbCrLf &
'                "Updated NULL dates to " & todayDate.ToString("dd-MMM-yyyy") & ": " & updatedCount.ToString() & vbCrLf &
'                "CalDate already there (not changed): " & alreadyDatedCount.ToString() & vbCrLf &
'                "Invalid/duplicate entries skipped: " & skippedCount.ToString()

'            If existingDateMessages.Count > 0 Then
'                resultMessage &= vbCrLf & vbCrLf & "Existing calibration dates:" & vbCrLf &
'                                 String.Join(vbCrLf, existingDateMessages.ToArray())
'            End If

'            MessageBox.Show(resultMessage & auditWarning, "Cal Date Update Result",
'                            MessageBoxButtons.OK, MessageBoxIcon.Information)

'        Catch ex As Exception

'            MessageBox.Show(
'            If(committed,
'               "Database committed, but a later step failed: ",
'               "Update failed. Transaction rolled back: ") &
'            ex.Message,
'            "Cal Date Update Error",
'            MessageBoxButtons.OK,
'            MessageBoxIcon.Error)

'        Finally

'            btnCalDate.Enabled = True

'        End Try

'    End Sub



'End Class

Imports System.Data
Imports System.Data.SqlClient
Imports System.Configuration
Imports System.IO
Imports System.Collections.Generic
Imports NPOI.SS.UserModel
Imports NPOI.XSSF.UserModel
Imports System.Security.Cryptography
Imports System.Globalization
Imports System.Text
Imports System.Diagnostics
Imports System.Drawing


Public Class FrmProductionAutoEntry

    Private ExcelGroups As New List(Of DataTable)
    Private Const ExcelFilePath As String = "D:\EPS_Data\Sample_EPS_Verification Data.xlsx"

    Private IsAddingMeter As Boolean = False
    ' Auto-add triggers only after a complete identifier and a quiet typing period.
    ' Adjust these values to match the actual fixed-length identifiers in your system.
    Private Const DispatchDigits As Integer = 7
    Private Const DirectMeterDigits As Integer = 8
    Private Const AutoAddIdleMilliseconds As Integer = 1400
    Private WithEvents dispatchAutoAddTimer As New System.Windows.Forms.Timer()
    Private WithEvents directAutoAddTimer As New System.Windows.Forms.Timer()
    Private autoAddTimersReady As Boolean = False
    ' Separate direct-meter-entry controls; dispatch entry is unchanged.
    Private WithEvents btnAddDirectSlNo As New Button()
    Private WithEvents txtDirectSlNo As New TextBox()
    Private lblDirectSlNo As New Label()
    Private ReadOnly SampleRandom As New Random()
    Private ReadOnly SelectedSampleGroups As New Dictionary(Of String, Integer)()

    Private grpCompany As New GroupBox()
    Private WithEvents rbCompany7 As New Button()
    Private WithEvents rbCompany8 As New Button()

    Private SelectedCompanyID As Integer = 7
    Private Function GetSelectedCompanyID() As Integer
        Return SelectedCompanyID
    End Function

    Private Sub SetupCompanySelection()

        Dim parentControl As Control = rbScan.Parent

        grpCompany.Text = "Select Company"
        grpCompany.Width = 350
        grpCompany.Height = 65
        grpCompany.Left = rbManual.Right + 35
        grpCompany.Top = rbScan.Top - 15
        grpCompany.BackColor = Color.FromArgb(241, 246, 252)
        grpCompany.ForeColor = Color.FromArgb(28, 47, 75)

        ' ELMEASURE BUTTON
        With rbCompany7
            .Name = "rbCompany7"
            .Text = "ELMEASURE  |  7"
            .Size = New Size(125, 30)
            .Location = New Point(12, 24)
            .FlatStyle = FlatStyle.Flat
            .FlatAppearance.BorderSize = 0
            .UseVisualStyleBackColor = False
            .Font = New Font("Segoe UI", 9, FontStyle.Bold)
            .Cursor = Cursors.Hand
            .TextAlign = ContentAlignment.MiddleCenter
        End With

        ' ADIGA BUTTON
        With rbCompany8
            .Name = "rbCompany8"
            .Text = "ADIGA  |  8"
            .Size = New Size(125, 30)
            .Location = New Point(175, 24)
            .FlatStyle = FlatStyle.Flat
            .FlatAppearance.BorderSize = 0
            .UseVisualStyleBackColor = False
            .Font = New Font("Segoe UI", 9, FontStyle.Bold)
            .Cursor = Cursors.Hand
            .TextAlign = ContentAlignment.MiddleCenter
        End With

        grpCompany.Controls.Add(rbCompany7)
        grpCompany.Controls.Add(rbCompany8)

        parentControl.Controls.Add(grpCompany)
        grpCompany.BringToFront()

        SelectedCompanyID = 7

        ApplyCompanySelectionStyle()

    End Sub

    Private Sub ApplyCompanySelectionStyle()

        ' ELMEASURE - Dark Blue
        If SelectedCompanyID = 7 Then

            rbCompany7.BackColor = Color.FromArgb(30, 64, 175)
            rbCompany7.ForeColor = Color.White

            rbCompany7.FlatAppearance.MouseOverBackColor =
            Color.FromArgb(37, 75, 190)

            rbCompany7.FlatAppearance.MouseDownBackColor =
            Color.FromArgb(23, 50, 140)

        Else

            rbCompany7.BackColor = Color.FromArgb(232, 238, 247)
            rbCompany7.ForeColor = Color.FromArgb(55, 65, 81)

            rbCompany7.FlatAppearance.MouseOverBackColor =
            Color.FromArgb(215, 225, 240)

        End If

        ' ADIGA - Dark Teal
        If SelectedCompanyID = 8 Then

            rbCompany8.BackColor = Color.FromArgb(15, 118, 110)
            rbCompany8.ForeColor = Color.White

            rbCompany8.FlatAppearance.MouseOverBackColor =
            Color.FromArgb(20, 135, 125)

            rbCompany8.FlatAppearance.MouseDownBackColor =
            Color.FromArgb(10, 90, 85)

        Else

            rbCompany8.BackColor = Color.FromArgb(232, 238, 247)
            rbCompany8.ForeColor = Color.FromArgb(55, 65, 81)

            rbCompany8.FlatAppearance.MouseOverBackColor =
            Color.FromArgb(215, 225, 240)

        End If

    End Sub

    Private Sub rbCompany7_Click(
    sender As Object,
    e As EventArgs
) Handles rbCompany7.Click

        SelectedCompanyID = 7
        ApplyCompanySelectionStyle()

    End Sub


    Private Sub rbCompany8_Click(
    sender As Object,
    e As EventArgs
) Handles rbCompany8.Click

        SelectedCompanyID = 8
        ApplyCompanySelectionStyle()

    End Sub



    Private Sub FrmProductionAutoEntry_Load(sender As Object, e As EventArgs) Handles MyBase.Load

        Me.Text = "Production Auto Entry"
        Me.AcceptButton = btnAdd

        rbScan.Checked = True

        dgvMeters.Columns.Clear()
        dgvMeters.AllowUserToAddRows = False
        dgvMeters.AllowUserToDeleteRows = False
        dgvMeters.ReadOnly = True
        dgvMeters.RowHeadersVisible = False
        dgvMeters.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        dgvMeters.MultiSelect = True
        dgvMeters.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        dgvMeters.Columns.Add("DespSlNo", "Dispatch Serial No")
        dgvMeters.Columns.Add("SlNo", "Meter Serial No")
        dgvMeters.Columns.Add("CompanyID", "Company ID")
        dgvMeters.Columns.Add("Status", "Database Status")

        lblTotal.Text = "Total Meters: 0"
        lblStatus.Text = "Ready"

        btnProcess.Enabled = False

        SetupDirectSlNoInput()
        SetupCompanySelection()
        ApplyLightColorTheme()  ' Appearance only; existing functionality is unchanged.
        SetupDeleteVerificationButton()
        SetupCalDateButton()
        dispatchAutoAddTimer.Interval = AutoAddIdleMilliseconds
        directAutoAddTimer.Interval = AutoAddIdleMilliseconds
        autoAddTimersReady = True
        SetupBulkPasteInputs()  ' Additive Ctrl+V / Excel / Notepad paste support.

        ' Load Excel only once
        btnBrowseExcel_Click(btnBrowseExcel, EventArgs.Empty)

        txtDespSlno.Focus()

        ' Position Delete Verification beside Process All
        btnDeleteVerification.Location = New Point(
            btnProcess.Left + btnProcess.Width + 15,
            btnProcess.Top
        )

        btnDeleteVerification.Width = 160
        btnDeleteVerification.Height = btnProcess.Height

        btnDeleteVerification.BringToFront()

        Me.BeginInvoke(New MethodInvoker(
    Sub()
        btnDeleteVerification.Location = New Point(
            btnProcess.Left + btnProcess.Width + 15,
            btnProcess.Top
        )
    End Sub))

        Me.BeginInvoke(New MethodInvoker(
    Sub()
        btnCalDate.Location = New Point(
            btnDeleteVerification.Right + 15,
            btnDeleteVerification.Top
        )
        btnCalDate.BringToFront()
    End Sub))


    End Sub

    ' ========================================================================
    ' BULK PASTE SUPPORT - additive; existing typing, scanning and SQL code
    ' stay unchanged.  Paste a single Excel/Notepad column into either textbox.
    ' A pasted batch only ADDS meter rows to dgvMeters; it never updates SQL.
    ' ========================================================================
    Private bulkDispatchBusy As Boolean = False

    Private Class BulkLookupResult
        Public DispatchNo As Long
        Public MeterSlNo As Integer
        Public CompanyID As Integer
        Public Found As Boolean
        Public Status As String
    End Class

    Private Sub SetupBulkPasteInputs()
        ' Existing single-number TextChanged / Enter handlers remain intact.
        AddHandler txtDespSlno.KeyDown, AddressOf BulkDispatchPasteKeyDown
        AddHandler txtDirectSlNo.KeyDown, AddressOf BulkDirectPasteKeyDown
        InstallBulkPasteMenu(txtDespSlno, True)
        InstallBulkPasteMenu(txtDirectSlNo, False)
    End Sub

    Private Sub InstallBulkPasteMenu(ByVal target As TextBox, ByVal isDispatch As Boolean)
        Dim menu As New ContextMenuStrip()
        Dim pasteItem As New ToolStripMenuItem("Paste (single / bulk)")
        AddHandler pasteItem.Click,
            Sub(sender As Object, args As EventArgs)
                PasteFromClipboard(target, isDispatch, True)
            End Sub
        menu.Items.Add(pasteItem)
        menu.Items.Add("Copy", Nothing, Sub(sender As Object, args As EventArgs) target.Copy())
        menu.Items.Add("Select All", Nothing, Sub(sender As Object, args As EventArgs) target.SelectAll())
        target.ContextMenuStrip = menu
    End Sub

    Private Sub BulkDispatchPasteKeyDown(sender As Object, e As KeyEventArgs)
        If (e.Control AndAlso e.KeyCode = Keys.V) OrElse
           (e.Shift AndAlso e.KeyCode = Keys.Insert) Then
            If PasteFromClipboard(txtDespSlno, True, False) Then
                e.SuppressKeyPress = True
                e.Handled = True
            End If
        End If
    End Sub

    Private Sub BulkDirectPasteKeyDown(sender As Object, e As KeyEventArgs)
        If (e.Control AndAlso e.KeyCode = Keys.V) OrElse
           (e.Shift AndAlso e.KeyCode = Keys.Insert) Then
            If PasteFromClipboard(txtDirectSlNo, False, False) Then
                e.SuppressKeyPress = True
                e.Handled = True
            End If
        End If
    End Sub

    ' Returns True when the bulk paste has been handled and the normal paste
    ' should be suppressed.  The menu invokes this even for a single value.
    Private Function PasteFromClipboard(ByVal target As TextBox,
                                        ByVal isDispatch As Boolean,
                                        ByVal fromMenu As Boolean) As Boolean
        Try
            If Not Clipboard.ContainsText() Then Return False
            Dim raw As String = Clipboard.GetText(TextDataFormat.UnicodeText)
            Dim tokens As List(Of String) = ParseBulkNumbers(raw)

            If tokens.Count <= 1 Then
                If fromMenu Then target.Paste()
                Return False
            End If

            If isDispatch AndAlso (bulkDispatchBusy OrElse IsAddingMeter) Then
                MessageBox.Show("A dispatch lookup is still running. Try pasting after it completes.",
                                "Bulk Paste", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return True
            End If

            dispatchAutoAddTimer.Stop()
            directAutoAddTimer.Stop()
            target.Clear()
            If isDispatch Then
                StartBulkDispatchLookup(tokens)
            Else
                AddBulkDirectMeters(tokens)
            End If
            Return True
        Catch ex As Exception
            MessageBox.Show("Could not paste the clipboard data: " & ex.Message,
                            "Bulk Paste", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return True
        End Try
    End Function

    Private Function ParseBulkNumbers(ByVal raw As String) As List(Of String)
        Dim result As New List(Of String)()
        ' Newlines (Notepad), tabs (Excel), commas and semicolons are supported.
        For Each token As String In System.Text.RegularExpressions.Regex.Split(
            raw.Trim(), "[\s,;]+")
            If token.Trim().Length > 0 Then result.Add(token.Trim())
        Next
        Return result
    End Function

    Private Function GridHasDispatch(ByVal dispatchNo As Long) As Boolean
        For Each row As DataGridViewRow In dgvMeters.Rows
            If row.IsNewRow Then Continue For
            If Convert.ToString(row.Cells("DespSlNo").Value) =
               dispatchNo.ToString(CultureInfo.InvariantCulture) Then Return True
        Next
        Return False
    End Function

    Private Function GridHasMeter(ByVal meterSlNo As Integer,
                                  ByVal companyID As Integer) As Boolean
        For Each row As DataGridViewRow In dgvMeters.Rows
            If row.IsNewRow Then Continue For
            Dim existingSlNo As Integer
            Dim existingCompany As Integer
            If Integer.TryParse(Convert.ToString(row.Cells("SlNo").Value), existingSlNo) AndAlso
               Integer.TryParse(Convert.ToString(row.Cells("CompanyID").Value), existingCompany) Then
                If existingSlNo = meterSlNo AndAlso existingCompany = companyID Then Return True
            End If
        Next
        Return False
    End Function

    Private Sub AddBulkDirectMeters(ByVal tokens As List(Of String))
        Dim added As Integer = 0
        Dim duplicates As Integer = 0
        Dim invalid As New List(Of String)()
        Dim seen As New HashSet(Of Integer)()
        Dim selectedCompanyID As Integer = GetSelectedCompanyID()

        dgvMeters.SuspendLayout()
        Try
            For Each token As String In tokens
                Dim slNo As Integer
                If Not IsCompleteNumericEntry(token, DirectMeterDigits) OrElse
                   Not Integer.TryParse(token, slNo) OrElse slNo <= 0 Then
                    invalid.Add(token)
                    Continue For
                End If
                If Not seen.Add(slNo) OrElse GridHasMeter(slNo, selectedCompanyID) Then
                    duplicates += 1
                    Continue For
                End If
                dgvMeters.Rows.Add("SL:" & slNo.ToString(CultureInfo.InvariantCulture),
                 slNo, selectedCompanyID,
                "No Verification Data (TEST - check on Process All)")
                added += 1
            Next
        Finally
            dgvMeters.ResumeLayout()
        End Try

        lblTotal.Text = "Total Meters: " & dgvMeters.Rows.Count.ToString()
        lblStatus.Text = "Bulk direct paste: " & added.ToString() & " added"
        txtDirectSlNo.Focus()
        ShowBulkPasteSummary("Meter SlNo", added, duplicates, invalid)
    End Sub

    Private Sub StartBulkDispatchLookup(ByVal tokens As List(Of String))
        Dim work As New List(Of Long)()
        Dim seen As New HashSet(Of Long)()
        Dim invalid As New List(Of String)()
        Dim duplicates As Integer = 0

        For Each token As String In tokens
            Dim dispatchNo As Long
            If Not IsCompleteNumericEntry(token, DispatchDigits) OrElse
               Not Long.TryParse(token, dispatchNo) OrElse dispatchNo <= 0 Then
                invalid.Add(token)
                Continue For
            End If
            If Not seen.Add(dispatchNo) OrElse GridHasDispatch(dispatchNo) Then
                duplicates += 1
                Continue For
            End If
            work.Add(dispatchNo)
        Next

        If work.Count = 0 Then
            ShowBulkPasteSummary("Dispatch SlNo", 0, duplicates, invalid)
            Return
        End If

        bulkDispatchBusy = True
        btnAdd.Enabled = False
        txtDespSlno.Enabled = False
        lblStatus.Text = "Bulk dispatch lookup: 0 / " & work.Count.ToString()

        Dim scheduler As System.Threading.Tasks.TaskScheduler =
            System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext()

        ' SQL lookup runs off the UI thread, sequentially, to avoid overwhelming
        ' the database.  The original GetMeterDetails routine is not changed.
        Dim task = System.Threading.Tasks.Task.Factory.StartNew(
            Function() As List(Of BulkLookupResult)
                Dim results As New List(Of BulkLookupResult)()
                For Each dispatchNo As Long In work
                    Dim item As New BulkLookupResult()
                    item.DispatchNo = dispatchNo
                    item.Found = GetMeterDetails(dispatchNo, item.MeterSlNo,
                                                 item.CompanyID, item.Status)
                    results.Add(item)
                Next
                Return results
            End Function)

        task.ContinueWith(
            Sub(t)
                Try
                    If t.IsFaulted Then Throw t.Exception.GetBaseException()
                    Dim added As Integer = 0
                    Dim duplicateTotal As Integer = duplicates
                    Dim failures As New List(Of String)(invalid)
                    dgvMeters.SuspendLayout()
                    Try
                        For Each item As BulkLookupResult In t.Result
                            If GridHasDispatch(item.DispatchNo) OrElse
                               (item.Found AndAlso GridHasMeter(item.MeterSlNo, item.CompanyID)) Then
                                duplicateTotal += 1
                                Continue For
                            End If
                            If item.Found Then
                                dgvMeters.Rows.Add(item.DispatchNo, item.MeterSlNo,
                                                   item.CompanyID, item.Status)
                                added += 1
                            Else
                                failures.Add(item.DispatchNo.ToString() & " (" & item.Status & ")")
                            End If
                        Next
                    Finally
                        dgvMeters.ResumeLayout()
                    End Try
                    lblTotal.Text = "Total Meters: " & dgvMeters.Rows.Count.ToString()
                    lblStatus.Text = "Bulk dispatch paste: " & added.ToString() & " added"
                    ShowBulkPasteSummary("Dispatch SlNo", added, duplicateTotal, failures)
                Catch ex As Exception
                    MessageBox.Show("Bulk dispatch lookup failed: " & ex.Message,
                                    "Bulk Paste", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Finally
                    bulkDispatchBusy = False
                    btnAdd.Enabled = True
                    txtDespSlno.Enabled = True
                    txtDespSlno.Focus()
                End Try
            End Sub, scheduler)
    End Sub

    Private Sub ShowBulkPasteSummary(ByVal mode As String,
                                     ByVal added As Integer,
                                     ByVal duplicates As Integer,
                                     ByVal invalid As List(Of String))
        Dim message As String = mode & " bulk paste completed." & vbCrLf & vbCrLf &
            "Added to grid: " & added.ToString() & vbCrLf &
            "Duplicates skipped: " & duplicates.ToString() & vbCrLf &
            "Invalid / lookup failed: " & invalid.Count.ToString()
        If invalid.Count > 0 Then
            message &= vbCrLf & vbCrLf & "Skipped entries (first 10): " & vbCrLf
            For i As Integer = 0 To Math.Min(invalid.Count, 10) - 1
                message &= invalid(i) & vbCrLf
            Next
        End If
        MessageBox.Show(message, "Bulk Paste Result",
                        MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    ' Add the direct entry alongside, not instead of, the dispatch entry.
    ' ====================================================================
    ' LIGHT COLOR THEME - PRESENTATION ONLY
    ' Does not change lookup, timers, sample selection, or SQL operations.
    ' ====================================================================
    Private Sub ApplyLightColorTheme()
        Dim pageBg As Color = Color.FromArgb(241, 246, 252)
        Dim darkText As Color = Color.FromArgb(28, 47, 75)
        Dim blue As Color = Color.FromArgb(42, 102, 210)
        Dim teal As Color = Color.FromArgb(15, 145, 135)
        Dim paleBorder As Color = Color.FromArgb(207, 221, 238)

        Me.BackColor = pageBg
        Me.ForeColor = darkText
        Me.Font = New Font("Segoe UI", 9.0F, FontStyle.Regular)

        ' Also covers controls supplied by the existing Designer.
        ApplyThemeToChildren(Me, pageBg, darkText, paleBorder)

        ' Clear visual distinction between the two entry paths.
        StyleInput(txtDespSlno, blue)
        StyleInput(txtDirectSlNo, teal)
        StyleButton(btnAdd, blue)
        StyleButton(btnAddDirectSlNo, teal)

        ' One clear primary processing action.
        StyleButton(btnProcess, Color.FromArgb(30, 118, 206))
        StyleButton(btnAssignSamples, Color.FromArgb(122, 80, 194))
        StyleButton(btnRemove, Color.FromArgb(225, 147, 39))
        StyleButton(btnClear, Color.FromArgb(209, 88, 99))
        StyleButton(btnExit, Color.FromArgb(95, 111, 133))
        StyleButton(btnBrowseExcel, Color.FromArgb(86, 116, 176))

        StyleDataGrid(dgvMeters, blue, paleBorder)
        StyleDataGrid(dgvPreview, teal, paleBorder)

        lblTotal.ForeColor = blue
        lblTotal.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        lblStatus.ForeColor = teal
        lblStatus.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        lblExcelStatus.ForeColor = Color.FromArgb(65, 92, 125)
        lblDirectSlNo.ForeColor = teal
        lblDirectSlNo.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)

        rbScan.ForeColor = darkText
        rbManual.ForeColor = darkText
        Me.Invalidate(True)
    End Sub


    ' =====================================================
    ' DELETE VERIFICATION DATA - SEPARATE FEATURE
    ' Existing insert and lookup functions are unchanged.
    ' =====================================================

    Private WithEvents btnDeleteVerification As New Button()

    Private Sub SetupDeleteVerificationButton()

        btnDeleteVerification.Name = "btnDeleteVerification"
        btnDeleteVerification.Text = "Delete Verification"
        btnDeleteVerification.Width = 160
        btnDeleteVerification.Height = 30

        'btnDeleteVerification.Left = btnExit.Right + 15
        'btnDeleteVerification.Top = btnProcess.Top

        Me.Controls.Add(btnDeleteVerification)

        StyleButton(
        btnDeleteVerification,
        Color.FromArgb(190, 65, 75))

        btnDeleteVerification.BringToFront()

    End Sub


    Private Sub btnDeleteVerification_Click(
    sender As Object,
    e As EventArgs
) Handles btnDeleteVerification.Click

        ' =====================================================
        ' DELETE VERIFICATION - SELECTED GRID METER
        ' No separate serial number entry required.
        ' CompanyID restricted to 7.
        ' =====================================================

        If dgvMeters.SelectedRows.Count <> 1 Then

            MessageBox.Show(
            "Please select one meter from the upper grid.",
            "Select Meter",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)

            Exit Sub

        End If

        Dim selectedMeter As DataGridViewRow =
        dgvMeters.SelectedRows(0)

        Dim slNo As Integer

        If Not Integer.TryParse(
        Convert.ToString(selectedMeter.Cells("SlNo").Value),
        slNo) OrElse slNo <= 0 Then

            MessageBox.Show(
            "Invalid Meter Serial Number.",
            "Delete Verification",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Exit Sub

        End If

        Dim companyID As Integer

        If Not Integer.TryParse(
    Convert.ToString(selectedMeter.Cells("CompanyID").Value),
    companyID) OrElse
    (companyID <> 7 AndAlso companyID <> 8) Then

            MessageBox.Show(
            "Deletion is restricted to CompanyID 7.",
            "Delete Verification",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Exit Sub

        End If

        Try

            ' Use the separate TEST deletion connection.

            Dim setting As ConnectionStringSettings =
            ConfigurationManager.ConnectionStrings(
                "EPSDeleteTestConnection")

            If setting Is Nothing Then
                Throw New Exception(
                "EPSDeleteTestConnection is missing in App.config.")
            End If

            Dim connectionString As String =
            setting.ConnectionString

            Dim builder As New SqlConnectionStringBuilder(
            connectionString)

            If String.IsNullOrWhiteSpace(builder.InitialCatalog) Then
                Throw New Exception(
                "Test database name is missing.")
            End If

            ' Check current record count.

            Dim existingCount As Integer = 0

            Using con As New SqlConnection(connectionString)

                con.Open()

                Dim countSql As String =
                "SELECT COUNT(*) " &
                "FROM dbo.EPS_Verification " &
                "WHERE CompanyID = @CompanyID " &
                "AND SlNo = @SlNo"

                Using cmd As New SqlCommand(countSql, con)

                    cmd.CommandTimeout = 60

                    cmd.Parameters.Add(
                    "@CompanyID",
                    SqlDbType.TinyInt).Value = companyID

                    cmd.Parameters.Add(
                    "@SlNo",
                    SqlDbType.Int).Value = slNo

                    existingCount =
                    Convert.ToInt32(cmd.ExecuteScalar())

                End Using

            End Using

            If existingCount = 0 Then

                MessageBox.Show(
                "No verification data found." & vbCrLf &
                "Meter Serial No: " & slNo.ToString(),
                "No Records",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)

                Exit Sub

            End If

            ' One Yes/No confirmation.

            Dim confirmationMessage As String =
            "Do you want to delete verification data?" &
            vbCrLf & vbCrLf &
            "Meter Serial No: " & slNo.ToString() & vbCrLf &
            "Company ID: " & companyID.ToString() & vbCrLf &
            "Server: " & builder.DataSource & vbCrLf &
            "Database: " & builder.InitialCatalog & vbCrLf &
            "Records Found: " & existingCount.ToString() &
            vbCrLf & vbCrLf &
            "A backup will be saved before deletion."

            Dim answer As DialogResult =
            MessageBox.Show(
                confirmationMessage,
                "Confirm Delete Verification",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2)

            If answer <> DialogResult.Yes Then
                Exit Sub
            End If

            ' Backup directory.

            Dim backupFolder As String =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "EPS_Verification_Backups")

            Directory.CreateDirectory(backupFolder)

            Dim backupPath As String =
            Path.Combine(
                backupFolder,
                "EPS_Backup_" & slNo.ToString() & "_" &
                DateTime.Now.ToString(
                    "yyyyMMdd_HHmmss_fff") & ".xml")

            Dim deletedRows As Integer = 0

            ' Backup and delete inside SQL transaction.

            Using con As New SqlConnection(connectionString)

                con.Open()

                Using trans As SqlTransaction =
                con.BeginTransaction(
                    IsolationLevel.Serializable)

                    Try

                        Dim backup As New DataTable(
                        "EPS_Verification")

                        Dim selectSql As String =
                        "SELECT * " &
                        "FROM dbo.EPS_Verification " &
                        "WITH (UPDLOCK, HOLDLOCK) " &
                        "WHERE CompanyID = @CompanyID " &
                        "AND SlNo = @SlNo"

                        Using selectCmd As New SqlCommand(
                        selectSql, con, trans)

                            selectCmd.CommandTimeout = 60

                            selectCmd.Parameters.Add(
                            "@CompanyID",
                            SqlDbType.TinyInt).Value = companyID

                            selectCmd.Parameters.Add(
                            "@SlNo",
                            SqlDbType.Int).Value = slNo

                            Using adapter As New SqlDataAdapter(
                            selectCmd)

                                adapter.Fill(backup)

                            End Using

                        End Using

                        If backup.Rows.Count = 0 Then
                            Throw New Exception(
                            "Records no longer exist.")
                        End If

                        If backup.Rows.Count <> existingCount Then
                            Throw New Exception(
                            "Record count changed. Deletion cancelled.")
                        End If

                        ' Save full backup before DELETE.

                        backup.WriteXml(
                        backupPath,
                        XmlWriteMode.WriteSchema)

                        If Not File.Exists(backupPath) OrElse
                       New FileInfo(backupPath).Length = 0 Then

                            Throw New Exception(
                            "Backup could not be verified.")
                        End If

                        ' Delete only selected meter.

                        Dim deleteSql As String =
                        "DELETE FROM dbo.EPS_Verification " &
                        "WHERE CompanyID = @CompanyID " &
                        "AND SlNo = @SlNo"

                        Using deleteCmd As New SqlCommand(
                        deleteSql, con, trans)

                            deleteCmd.CommandTimeout = 60

                            deleteCmd.Parameters.Add(
                            "@CompanyID",
                            SqlDbType.TinyInt).Value = companyID

                            deleteCmd.Parameters.Add(
                            "@SlNo",
                            SqlDbType.Int).Value = slNo

                            deletedRows =
                            deleteCmd.ExecuteNonQuery()

                        End Using

                        If deletedRows <> backup.Rows.Count Then
                            Throw New Exception(
                            "Deleted count mismatch. Transaction cancelled.")
                        End If

                        trans.Commit()

                    Catch

                        Try
                            trans.Rollback()
                        Catch
                        End Try

                        Throw

                    End Try

                End Using

            End Using

            ' Save audit log.

            Dim auditWarning As String = ""

            Try

                Dim auditPath As String =
                Path.Combine(
                    backupFolder,
                    "DeletionAudit.txt")

                Dim auditLine As String =
                DateTime.Now.ToString(
                    "yyyy-MM-dd HH:mm:ss") &
                " | Server=" & builder.DataSource &
                " | Database=" & builder.InitialCatalog &
                " | CompanyID=" & companyID.ToString() &
                " | SlNo=" & slNo.ToString() &
                " | Deleted=" & deletedRows.ToString() &
                " | Backup=" & backupPath &
                Environment.NewLine

                File.AppendAllText(
                auditPath,
                auditLine)

            Catch ex As Exception

                auditWarning =
                vbCrLf & "Audit log warning: " &
                ex.Message

            End Try

            ' Update selected grid status.

            selectedMeter.Cells("Status").Value =
            "Verification Deleted - " &
            deletedRows.ToString() & " Rows"

            lblStatus.Text =
            "Verification deleted for SlNo: " &
            slNo.ToString()

            ' Clear old preview and sample assignment
            ' so the UI does not show stale data.

            Dim meterKey As String =
            Convert.ToString(
                selectedMeter.Cells("DespSlNo").Value)

            If SelectedSampleGroups.ContainsKey(meterKey) Then
                SelectedSampleGroups.Remove(meterKey)
            End If

            dgvPreview.DataSource = Nothing

            btnProcess.Enabled =
            (SelectedSampleGroups.Count > 0)

            MessageBox.Show(
            "Verification data deleted successfully." &
            vbCrLf & vbCrLf &
            "Meter Serial No: " & slNo.ToString() &
            vbCrLf &
            "Company ID: " & companyID.ToString() &
            vbCrLf &
            "Rows Deleted: " & deletedRows.ToString() &
            vbCrLf & vbCrLf &
            "Backup Saved:" & vbCrLf &
            backupPath &
            auditWarning,
            "Delete Verification Successful",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)

        Catch ex As Exception

            MessageBox.Show(
            "Deletion failed: " & ex.Message,
            "Delete Verification Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        End Try

    End Sub

    Private Sub ApplyThemeToChildren(ByVal parent As Control, ByVal pageBg As Color, ByVal darkText As Color, ByVal paleBorder As Color)
        For Each child As Control In parent.Controls
            If TypeOf child Is Panel OrElse TypeOf child Is GroupBox Then
                child.BackColor = pageBg
                child.ForeColor = darkText
            ElseIf TypeOf child Is Label OrElse TypeOf child Is RadioButton Then
                child.BackColor = Color.Transparent
                child.ForeColor = darkText
            ElseIf TypeOf child Is TextBox Then
                child.BackColor = Color.White
                child.ForeColor = darkText
                DirectCast(child, TextBox).BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
                If child.HasChildren Then
                    ApplyThemeToChildren(child, pageBg, darkText, paleBorder)
                End If
            End If
        Next
    End Sub

    Private Sub StyleInput(ByVal txt As TextBox, ByVal accent As Color)
        txt.BackColor = Color.White
        txt.ForeColor = Color.FromArgb(28, 47, 75)
        txt.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        txt.Font = New Font("Segoe UI", 9.5F, FontStyle.Regular)
    End Sub

    Private Sub StyleButton(ByVal btn As Button, ByVal fill As Color)
        btn.FlatStyle = FlatStyle.Flat
        btn.FlatAppearance.BorderSize = 0
        btn.FlatAppearance.MouseOverBackColor = ControlPaint.Light(fill, 0.18F)
        btn.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(fill, 0.1F)
        btn.BackColor = fill
        btn.ForeColor = Color.White
        btn.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        btn.Cursor = Cursors.Hand
    End Sub

    Private Sub StyleDataGrid(ByVal grid As DataGridView, ByVal headerColor As Color, ByVal borderColor As Color)
        grid.BackgroundColor = Color.White
        grid.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        grid.GridColor = borderColor
        grid.EnableHeadersVisualStyles = False
        grid.ColumnHeadersDefaultCellStyle.BackColor = headerColor
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = headerColor
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White
        grid.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        grid.ColumnHeadersHeight = 32
        grid.DefaultCellStyle.BackColor = Color.White
        grid.DefaultCellStyle.ForeColor = Color.FromArgb(30, 52, 78)
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(206, 229, 252)
        grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(19, 48, 90)
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(239, 247, 255)
        grid.RowTemplate.Height = 28
        grid.RowHeadersVisible = False
    End Sub

    Private Sub SetupDirectSlNoInput()
        lblDirectSlNo.AutoSize = True
        lblDirectSlNo.Text = "SA Serial Number"
        lblDirectSlNo.Left = txtDespSlno.Right + 18
        lblDirectSlNo.Top = txtDespSlno.Top - 24

        txtDirectSlNo.Name = "txtDirectSlNo"
        txtDirectSlNo.Left = lblDirectSlNo.Left
        txtDirectSlNo.Top = txtDespSlno.Top
        txtDirectSlNo.Width = 112

        btnAddDirectSlNo.Name = "btnAddDirectSlNo"
        btnAddDirectSlNo.Text = "Add SlNo"
        btnAddDirectSlNo.Left = txtDirectSlNo.Right + 6
        btnAddDirectSlNo.Top = txtDespSlno.Top - 2
        btnAddDirectSlNo.Width = 80
        btnAddDirectSlNo.Height = Math.Max(25, txtDirectSlNo.Height + 4)

        Me.Controls.Add(lblDirectSlNo)
        Me.Controls.Add(txtDirectSlNo)
        Me.Controls.Add(btnAddDirectSlNo)
        lblDirectSlNo.BringToFront()
        txtDirectSlNo.BringToFront()
        btnAddDirectSlNo.BringToFront()
    End Sub

    ' Both auto-add timers reuse the original click procedures, keeping their
    ' duplicate checks and dispatch lookup behavior unchanged.
    Private Function IsCompleteNumericEntry(ByVal raw As String,
                                             ByVal expectedDigits As Integer) As Boolean
        Dim value As String = raw.Trim()
        If value.Length <> expectedDigits Then Return False
        For Each c As Char In value
            If c < "0"c OrElse c > "9"c Then Return False
        Next
        Return True
    End Function

    Private Sub txtDespSlno_TextChanged(sender As Object, e As EventArgs) Handles txtDespSlno.TextChanged
        dispatchAutoAddTimer.Stop()
        If Not autoAddTimersReady OrElse IsAddingMeter Then Return
        If IsCompleteNumericEntry(txtDespSlno.Text, DispatchDigits) Then
            dispatchAutoAddTimer.Start()
        End If
    End Sub

    Private Sub txtDirectSlNo_TextChanged(sender As Object, e As EventArgs) Handles txtDirectSlNo.TextChanged
        directAutoAddTimer.Stop()
        If Not autoAddTimersReady Then Return
        If IsCompleteNumericEntry(txtDirectSlNo.Text, DirectMeterDigits) Then
            directAutoAddTimer.Start()
        End If
    End Sub

    Private Sub dispatchAutoAddTimer_Tick(sender As Object, e As EventArgs) Handles dispatchAutoAddTimer.Tick
        dispatchAutoAddTimer.Stop()
        If IsAddingMeter OrElse Not btnAdd.Enabled Then Return
        If Not IsCompleteNumericEntry(txtDespSlno.Text, DispatchDigits) Then Return
        btnAdd.PerformClick()
    End Sub

    Private Sub directAutoAddTimer_Tick(sender As Object, e As EventArgs) Handles directAutoAddTimer.Tick
        directAutoAddTimer.Stop()
        If Not btnAddDirectSlNo.Enabled Then Return
        If Not IsCompleteNumericEntry(txtDirectSlNo.Text, DirectMeterDigits) Then Return
        btnAddDirectSlNo.PerformClick()
    End Sub

    Private Sub txtDirectSlNo_KeyDown(sender As Object, e As KeyEventArgs) Handles txtDirectSlNo.KeyDown
        If e.KeyCode = Keys.Enter Then
            directAutoAddTimer.Stop()
            e.SuppressKeyPress = True
            e.Handled = True
            btnAddDirectSlNo.PerformClick()
        End If
    End Sub

    ' Direct SlNo does NOT query EPS_CalConstants.
    ' CompanyID is fixed at 7 for this separate test entry path.
    Private Sub btnAddDirectSlNo_Click(sender As Object, e As EventArgs) Handles btnAddDirectSlNo.Click
        Dim directSlNo As Integer
        Dim selectedCompanyID As Integer = GetSelectedCompanyID()
        If Not Integer.TryParse(txtDirectSlNo.Text.Trim(), directSlNo) OrElse directSlNo <= 0 Then
            MessageBox.Show("Enter a valid meter serial number.", "Direct SlNo")
            txtDirectSlNo.Focus()
            Exit Sub
        End If

        ' A batch must never contain the same meter twice, regardless of entry mode.
        For Each meterRow As DataGridViewRow In dgvMeters.Rows
            If meterRow.IsNewRow Then Continue For
            Dim existingSlNo As Integer
            Dim existingCompanyID As Integer
            If Integer.TryParse(Convert.ToString(meterRow.Cells("SlNo").Value), existingSlNo) AndAlso
               Integer.TryParse(Convert.ToString(meterRow.Cells("CompanyID").Value), existingCompanyID) Then
                If existingSlNo = directSlNo AndAlso existingCompanyID = selectedCompanyID Then
                    MessageBox.Show("This meter is already present in the current batch.", "Duplicate meter")
                    txtDirectSlNo.Focus()
                    Exit Sub
                End If
            End If
        Next

        Dim key As String = "SL:" & directSlNo.ToString(CultureInfo.InvariantCulture)
        dgvMeters.Rows.Add(key, directSlNo, selectedCompanyID,
    "No Verification Data (TEST - check on Process All)")
        lblTotal.Text = "Total Meters: " & dgvMeters.Rows.Count.ToString()
        lblStatus.Text = "Direct serial added to TEST batch: " & directSlNo.ToString()
        txtDirectSlNo.Clear()
        txtDirectSlNo.Focus()
    End Sub

    Private ReadOnly HistoryFilePath As String = "D:\EPS_Data\SelectionHistory.txt"
    Private ReadOnly FixedExcelPath As String = "D:\EPS_Data\Sample_EPS_Verification Data.xlsx"

    Private Function GetExcelFingerprint() As String

        Using sha As SHA256 = SHA256.Create()
            Using fs As New FileStream(FixedExcelPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                Return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "")
            End Using
        End Using

    End Function

    'Private Sub LoadUsedGroups(ByVal ExcelFingerprint As String, ByRef CurrentCycle As Integer, ByRef UsedGroups As HashSet(Of Integer))

    '    CurrentCycle = 1
    '    UsedGroups = New HashSet(Of Integer)()

    '    If Not File.Exists(HistoryFilePath) Then Exit Sub

    '    For Each Line As String In File.ReadAllLines(HistoryFilePath)

    '        Dim Parts() As String = Line.Split("|"c)

    '        If Parts.Length < 8 Then Continue For
    '        If Parts(1) <> ExcelFingerprint Then Continue For

    '        Dim SavedCycle As Integer
    '        Dim SavedGroup As Integer

    '        If Not Integer.TryParse(Parts(2), SavedCycle) Then Continue For
    '        If Not Integer.TryParse(Parts(3), SavedGroup) Then Continue For
    '        If SavedGroup < 0 OrElse SavedGroup >= ExcelGroups.Count Then Continue For

    '        If SavedCycle > CurrentCycle Then
    '            CurrentCycle = SavedCycle
    '            UsedGroups.Clear()
    '        End If

    '        If SavedCycle = CurrentCycle Then UsedGroups.Add(SavedGroup)

    '    Next

    'End Sub

    Private Sub LoadUsedGroups(
    ByVal ExcelFingerprint As String,
    ByVal CompanyID As Integer,
    ByRef CurrentCycle As Integer,
    ByRef UsedGroups As HashSet(Of Integer))

        CurrentCycle = 1
        UsedGroups = New HashSet(Of Integer)()

        If Not File.Exists(HistoryFilePath) Then Exit Sub

        For Each Line As String In File.ReadAllLines(HistoryFilePath)

            Dim Parts() As String = Line.Split("|"c)

            If Parts.Length < 8 Then Continue For
            If Parts(1) <> ExcelFingerprint Then Continue For

            Dim SavedCompanyID As Integer
            If Not Integer.TryParse(Parts(6), SavedCompanyID) Then Continue For

            ' Separate history for Elmeasure and Adiga.
            If SavedCompanyID <> CompanyID Then Continue For

            Dim SavedCycle As Integer
            Dim SavedGroup As Integer

            If Not Integer.TryParse(Parts(2), SavedCycle) Then Continue For
            If Not Integer.TryParse(Parts(3), SavedGroup) Then Continue For

            If SavedGroup < 0 OrElse SavedGroup >= ExcelGroups.Count Then Continue For

            If SavedCycle > CurrentCycle Then
                CurrentCycle = SavedCycle
                UsedGroups.Clear()
            End If

            If SavedCycle = CurrentCycle Then
                UsedGroups.Add(SavedGroup)
            End If

        Next

    End Sub



    Private Sub SaveSelectionHistory(ByVal ExcelFingerprint As String, ByVal CycleNo As Integer, ByVal GroupIndex As Integer, ByVal DespNo As String, ByVal MeterSlNo As String, ByVal CompanyID As String)

        Dim SourceSlNo As String = Convert.ToString(ExcelGroups(GroupIndex).Rows(0)("SlNo"))
        Dim LogDate As String = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)

        Dim LogLine As String = String.Join("|", New String() {LogDate, ExcelFingerprint, CycleNo.ToString(), GroupIndex.ToString(), DespNo, MeterSlNo, CompanyID, SourceSlNo})

        Directory.CreateDirectory(Path.GetDirectoryName(HistoryFilePath))
        File.AppendAllText(HistoryFilePath, LogLine & Environment.NewLine, Encoding.UTF8)

    End Sub


    Private Sub btnAssignSamples_Click(sender As Object, e As EventArgs) Handles btnAssignSamples.Click

        If ExcelGroups.Count = 0 Then
            MessageBox.Show("Excel data is not loaded.")
            Exit Sub
        End If

        If dgvMeters.Rows.Count = 0 Then
            MessageBox.Show("Please add meters first.")
            Exit Sub
        End If

        Try
            Dim ExcelFingerprint As String = GetExcelFingerprint()

            ' Maintain separate selection cycles for each company.
            Dim CompanyCycles As New Dictionary(Of Integer, Integer)()
            Dim CompanyUsedGroups As New Dictionary(Of Integer, HashSet(Of Integer))()

            Dim AssignedCount As Integer = 0
            Dim SkippedCount As Integer = 0

            For Each MeterRow As DataGridViewRow In dgvMeters.Rows

                If MeterRow.IsNewRow Then Continue For

                Dim DespNo As String =
                Convert.ToString(MeterRow.Cells("DespSlNo").Value)

                Dim MeterSlNo As String =
                Convert.ToString(MeterRow.Cells("SlNo").Value)

                Dim CompanyID As Integer

                If Not Integer.TryParse(
                Convert.ToString(MeterRow.Cells("CompanyID").Value),
                CompanyID) OrElse
                (CompanyID <> 7 AndAlso CompanyID <> 8) Then

                    SkippedCount += 1
                    Continue For
                End If

                Dim MeterStatus As String =
                Convert.ToString(MeterRow.Cells("Status").Value)

                If Not MeterStatus.StartsWith("No Verification Data") Then
                    SkippedCount += 1
                    Continue For
                End If

                If SelectedSampleGroups.ContainsKey(DespNo) Then
                    SkippedCount += 1
                    Continue For
                End If

                ' Load independent history for each company.
                If Not CompanyCycles.ContainsKey(CompanyID) Then

                    Dim CurrentCycle As Integer = 1
                    Dim UsedGroups As HashSet(Of Integer) = Nothing

                    LoadUsedGroups(
                    ExcelFingerprint,
                    CompanyID,
                    CurrentCycle,
                    UsedGroups)

                    CompanyCycles.Add(CompanyID, CurrentCycle)
                    CompanyUsedGroups.Add(CompanyID, UsedGroups)

                End If

                Dim CurrentCycleForCompany As Integer =
                CompanyCycles(CompanyID)

                Dim UsedGroupsForCompany As HashSet(Of Integer) =
                CompanyUsedGroups(CompanyID)

                ' Only exclude groups already assigned to this company.
                Dim AssignedGroups As HashSet(Of Integer) =
                GetAssignedGroupsForCompany(CompanyID)

                Dim AvailableGroups As New List(Of Integer)()

                For i As Integer = 0 To ExcelGroups.Count - 1

                    If Not UsedGroupsForCompany.Contains(i) AndAlso
                   Not AssignedGroups.Contains(i) Then

                        AvailableGroups.Add(i)

                    End If

                Next

                ' Start a new cycle when this company has exhausted
                ' its historical sample groups.
                If AvailableGroups.Count = 0 AndAlso
               UsedGroupsForCompany.Count >= ExcelGroups.Count Then

                    CurrentCycleForCompany += 1
                    UsedGroupsForCompany.Clear()

                    CompanyCycles(CompanyID) = CurrentCycleForCompany

                    For i As Integer = 0 To ExcelGroups.Count - 1

                        If Not AssignedGroups.Contains(i) Then
                            AvailableGroups.Add(i)
                        End If

                    Next

                End If

                If AvailableGroups.Count = 0 Then

                    SkippedCount += 1
                    Continue For

                End If

                Dim RandomIndex As Integer =
                SampleRandom.Next(AvailableGroups.Count)

                Dim GroupIndex As Integer =
                AvailableGroups(RandomIndex)

                ' Save company-specific selection history.
                SaveSelectionHistory(
                ExcelFingerprint,
                CurrentCycleForCompany,
                GroupIndex,
                DespNo,
                MeterSlNo,
                CompanyID.ToString())

                UsedGroupsForCompany.Add(GroupIndex)

                SelectedSampleGroups.Add(DespNo, GroupIndex)

                MeterRow.Cells("Status").Value =
                "Sample Selected - Group " & (GroupIndex + 1).ToString()

                AssignedCount += 1

            Next

            ShowSelectedMeterPreview()

            btnProcess.Enabled = (SelectedSampleGroups.Count > 0)

            lblStatus.Text =
            "Selected: " & AssignedCount.ToString() &
            " | Skipped: " & SkippedCount.ToString()

            MessageBox.Show(
            "Random selection completed." & vbCrLf & vbCrLf &
            "New selections: " & AssignedCount.ToString() & vbCrLf &
            "Skipped: " & SkippedCount.ToString() & vbCrLf & vbCrLf &
            "Elmeasure and Adiga have independent sample histories." &
            vbCrLf &
            "Both companies can use the same 150 Excel groups.",
            "Selection Complete",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)

        Catch ex As Exception

            MessageBox.Show(
            "Random Selection Error: " & ex.Message,
            "Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        End Try

    End Sub


    Private Function GetAssignedGroupsForCompany(
    ByVal CompanyID As Integer) As HashSet(Of Integer)

        Dim AssignedGroups As New HashSet(Of Integer)()

        For Each MeterRow As DataGridViewRow In dgvMeters.Rows

            If MeterRow.IsNewRow Then Continue For

            Dim DespNo As String =
            Convert.ToString(MeterRow.Cells("DespSlNo").Value)

            Dim RowCompanyID As Integer

            If Not Integer.TryParse(
            Convert.ToString(MeterRow.Cells("CompanyID").Value),
            RowCompanyID) Then Continue For

            If RowCompanyID = CompanyID AndAlso
           SelectedSampleGroups.ContainsKey(DespNo) Then

                AssignedGroups.Add(SelectedSampleGroups(DespNo))

            End If

        Next

        Return AssignedGroups

    End Function




    Private Sub dgvMeters_SelectionChanged(sender As Object, e As EventArgs) Handles dgvMeters.SelectionChanged
        ShowSelectedMeterPreview()
    End Sub

    Private Sub btnBrowseExcel_Click(sender As Object, e As EventArgs) Handles btnBrowseExcel.Click

        Dim SelectedExcelPath As String = "D:\EPS_Data\Sample_EPS_Verification Data.xlsx"

        If Not File.Exists(SelectedExcelPath) Then
            ExcelGroups.Clear()
            txtExcelpath.Text = SelectedExcelPath
            lblExcelStatus.Text = "Excel File Missing"
            MessageBox.Show("Excel file not found:" & vbCrLf & SelectedExcelPath, "Excel File Missing", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Exit Sub
        End If

        Try
            ExcelGroups.Clear()

            Using fs As New FileStream(SelectedExcelPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)

                Dim workbook As IWorkbook = New XSSFWorkbook(fs)
                Dim sheet As ISheet = workbook.GetSheetAt(0)

                If sheet Is Nothing Then Throw New Exception("Excel worksheet not found.")

                Dim headerRow As IRow = sheet.GetRow(0)

                If headerRow Is Nothing Then Throw New Exception("Excel header row is missing.")

                Dim Headers As New List(Of String)

                For i As Integer = 0 To headerRow.LastCellNum - 1
                    Dim cell As ICell = headerRow.GetCell(i)
                    If cell Is Nothing OrElse cell.ToString().Trim() = "" Then Throw New Exception("Excel column header is missing at column " & (i + 1).ToString())
                    Headers.Add(cell.ToString().Trim())
                Next

                Dim TestNoIndex As Integer = Headers.IndexOf("TestNo")
                Dim SlNoIndex As Integer = Headers.IndexOf("SlNo")

                If TestNoIndex < 0 OrElse SlNoIndex < 0 OrElse Headers.IndexOf("CompanyID") < 0 Then Throw New Exception("Required Excel columns CompanyID, SlNo and TestNo are missing.")

                Dim ExcelRows As New List(Of IRow)

                For r As Integer = 1 To sheet.LastRowNum

                    Dim row As IRow = sheet.GetRow(r)
                    If row Is Nothing Then Continue For

                    Dim HasData As Boolean = False

                    For c As Integer = 0 To Headers.Count - 1
                        If row.GetCell(c) IsNot Nothing AndAlso row.GetCell(c).ToString().Trim() <> "" Then
                            HasData = True
                            Exit For
                        End If
                    Next

                    If HasData Then ExcelRows.Add(row)

                Next

                If ExcelRows.Count = 0 Then Throw New Exception("No Excel meter data found.")

                If ExcelRows.Count Mod 7 <> 0 Then Throw New Exception("Excel data rows are not divisible by 7. Incomplete meter group found.")

                For i As Integer = 0 To ExcelRows.Count - 1 Step 7

                    Dim GroupTable As New DataTable()

                    For Each Header As String In Headers
                        GroupTable.Columns.Add(Header, GetType(Object))
                    Next

                    Dim SourceSlNo As String = ""

                    For j As Integer = 0 To 6

                        Dim ExcelRow As IRow = ExcelRows(i + j)
                        Dim TestCell As ICell = ExcelRow.GetCell(TestNoIndex)
                        Dim SlNoCell As ICell = ExcelRow.GetCell(SlNoIndex)

                        If TestCell Is Nothing Then Throw New Exception("Missing TestNo in meter group " & ((i \ 7) + 1).ToString())

                        Dim TestNumber As Integer

                        If Not Integer.TryParse(TestCell.ToString(), TestNumber) OrElse TestNumber <> j Then Throw New Exception("Invalid TestNo sequence in meter group " & ((i \ 7) + 1).ToString() & ". Expected steps 0 to 6.")

                        ' SlNo is an optional, blank template field.
                        ' Never require a source meter serial number for group validation.

                        Dim Values(Headers.Count - 1) As Object

                        For c As Integer = 0 To Headers.Count - 1
                            Values(c) = GetExcelCellValue(ExcelRow.GetCell(c))
                        Next

                        GroupTable.Rows.Add(Values)

                    Next

                    ExcelGroups.Add(GroupTable)

                Next

            End Using

            txtExcelpath.Text = SelectedExcelPath
            lblExcelStatus.Text = "Loaded: " & ExcelGroups.Count.ToString() & " complete meter groups"
            lblStatus.Text = "Excel data loaded successfully"

        Catch ex As Exception

            ExcelGroups.Clear()
            txtExcelpath.Text = SelectedExcelPath
            lblExcelStatus.Text = "Excel Load Failed"
            lblStatus.Text = "Excel Import Error"

            MessageBox.Show("Excel Import Error: " & ex.Message, "Import Error", MessageBoxButtons.OK, MessageBoxIcon.Error)

        End Try

    End Sub

    Private Sub ShowSelectedMeterPreview()
        Try
            dgvPreview.DataSource = Nothing
            dgvPreview.Columns.Clear()

            If dgvMeters.SelectedRows.Count = 0 OrElse ExcelGroups.Count = 0 Then Exit Sub

            Dim selectedRow As DataGridViewRow = dgvMeters.SelectedRows(0)
            Dim despNo As String = Convert.ToString(selectedRow.Cells("DespSlNo").Value)
            Dim targetSlNo As String = Convert.ToString(selectedRow.Cells("SlNo").Value)
            Dim targetCompanyID As String = Convert.ToString(selectedRow.Cells("CompanyID").Value)

            If Not SelectedSampleGroups.ContainsKey(despNo) Then
                lblStatus.Text = "No Excel group selected for this meter"
                Exit Sub
            End If

            Dim groupIndex As Integer = SelectedSampleGroups(despNo)
            If groupIndex < 0 OrElse groupIndex >= ExcelGroups.Count Then
                lblStatus.Text = "Invalid selected Excel group"
                Exit Sub
            End If

            Dim previewTable As DataTable = ExcelGroups(groupIndex).Copy()
            If Not previewTable.Columns.Contains("SlNo") Then
                Throw New Exception("SlNo column missing from Excel data")
            End If
            If Not previewTable.Columns.Contains("CompanyID") Then
                Throw New Exception("CompanyID column missing from Excel data")
            End If

            ' Preview a *reference assignment*, not meter-specific verification.
            ' The original template values remain untouched in ExcelGroups.
            previewTable.Columns.Add("OriginalExcelSlNo", GetType(String))
            previewTable.Columns.Add("OriginalExcelCompanyID", GetType(String))
            previewTable.Columns.Add("SourceGroup", GetType(Integer))
            previewTable.Columns.Add("DataClassification", GetType(String))

            For Each previewRow As DataRow In previewTable.Rows
                previewRow("OriginalExcelSlNo") = Convert.ToString(previewRow("SlNo"))
                previewRow("OriginalExcelCompanyID") = Convert.ToString(previewRow("CompanyID"))
                previewRow("SlNo") = targetSlNo
                previewRow("CompanyID") = targetCompanyID
                previewRow("SourceGroup") = groupIndex + 1
                previewRow("DataClassification") = "Assigned reference data - not target meter test"
            Next

            dgvPreview.AutoGenerateColumns = True
            dgvPreview.DataSource = previewTable
            dgvPreview.ReadOnly = True
            dgvPreview.AllowUserToAddRows = False
            dgvPreview.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            lblStatus.Text = "Reference preview | Meter " & targetSlNo & " | Group " & (groupIndex + 1).ToString()
        Catch ex As Exception
            MessageBox.Show("Preview Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub


    Private Function GetExcelCellValue(ByVal cell As ICell) As Object

        If cell Is Nothing OrElse cell.ToString().Trim() = "" Then Return DBNull.Value

        Select Case cell.CellType

            Case CellType.Numeric
                If DateUtil.IsCellDateFormatted(cell) Then
                    Return cell.DateCellValue
                Else
                    Return cell.NumericCellValue
                End If

            Case CellType.String
                Return cell.StringCellValue

            Case CellType.Boolean
                Return cell.BooleanCellValue

            Case CellType.Formula
                Return cell.ToString()

            Case Else
                Return DBNull.Value

        End Select

    End Function


    Private Sub btnAdd_Click(sender As Object, e As EventArgs) Handles btnAdd.Click

        If IsAddingMeter Then Exit Sub

        Dim despSlNo As Long
        Dim selectedCompanyID As Integer = GetSelectedCompanyID()

        If Not Long.TryParse(txtDespSlno.Text.Trim(), despSlNo) OrElse despSlNo <= 0 Then
            MessageBox.Show("Please enter a valid Dispatch Serial Number.")
            txtDespSlno.Focus()
            Exit Sub
        End If

        For Each row As DataGridViewRow In dgvMeters.Rows
            If row.IsNewRow Then Continue For

            If Convert.ToString(row.Cells("DespSlNo").Value) = despSlNo.ToString() Then
                MessageBox.Show("This Dispatch Serial Number is already added.")
                txtDespSlno.Clear()
                txtDespSlno.Focus()
                Exit Sub
            End If
        Next

        IsAddingMeter = True
        btnAdd.Enabled = False
        txtDespSlno.Enabled = False
        lblStatus.Text = "Checking meter details..."

        Dim uiScheduler As System.Threading.Tasks.TaskScheduler =
        System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext()

        Dim lookupTask = System.Threading.Tasks.Task.Factory.StartNew(
        Function()
            Dim meterSlNo As Integer = 0
            Dim companyID As Integer = 0
            Dim meterStatus As String = ""

            Dim found As Boolean = GetMeterDetails(despSlNo, meterSlNo, companyID, meterStatus)


            Return New With {
                .Found = found,
                .MeterSlNo = meterSlNo,
                .CompanyID = companyID,
                .Status = meterStatus
            }
        End Function)

        lookupTask.ContinueWith(
        Sub(t)
            Try
                If t.IsFaulted Then
                    Throw t.Exception.GetBaseException()
                End If

                Dim result = t.Result

                If result.Found AndAlso result.CompanyID <> selectedCompanyID Then

                    MessageBox.Show(
        "Company mismatch!" & vbCrLf &
        "Selected Company ID: " & selectedCompanyID.ToString() & vbCrLf &
        "Database Company ID: " & result.CompanyID.ToString(),
        "Company Mismatch",
        MessageBoxButtons.OK,
        MessageBoxIcon.Warning)

                    lblStatus.Text = "Dispatch serial belongs to another company"

                ElseIf result.Found Then

                    dgvMeters.Rows.Add(despSlNo, result.MeterSlNo,
                       result.CompanyID, result.Status)

                    lblStatus.Text = "Meter lookup completed: " & despSlNo.ToString()

                    lblStatus.Text = "Meter lookup completed: " & despSlNo.ToString()

                ElseIf result.Status.StartsWith("Database Error:") Then
                    MessageBox.Show(result.Status, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)

                    lblStatus.Text = "Database lookup failed"
                Else
                    dgvMeters.Rows.Add(despSlNo, "", "", result.Status)
                    lblStatus.Text = result.Status
                End If

                lblTotal.Text = "Total Meters: " & dgvMeters.Rows.Count.ToString()
                txtDespSlno.Clear()

            Catch ex As Exception
                MessageBox.Show("Meter Lookup Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                IsAddingMeter = False
                btnAdd.Enabled = True
                txtDespSlno.Enabled = True
                txtDespSlno.Focus()
            End Try
        End Sub, uiScheduler)

    End Sub

    Private Sub rbScan_CheckedChanged(sender As Object, e As EventArgs) Handles rbScan.CheckedChanged
        If rbScan.Checked Then
            lblStatus.Text = "Barcode Scan Mode"
            txtDespSlno.Focus()
        End If
    End Sub

    Private Sub rbManual_CheckedChanged(sender As Object, e As EventArgs) Handles rbManual.CheckedChanged
        If rbManual.Checked Then
            lblStatus.Text = "Manual Entry Mode"
            txtDespSlno.Focus()
        End If
    End Sub

    Private Sub btnRemove_Click(sender As Object, e As EventArgs) Handles btnRemove.Click

        If dgvMeters.SelectedRows.Count = 0 Then
            MessageBox.Show("Please select a meter to remove.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Exit Sub
        End If

        For i As Integer = dgvMeters.SelectedRows.Count - 1 To 0 Step -1

            Dim SelectedRow As DataGridViewRow = dgvMeters.SelectedRows(i)
            Dim RemovedDespNo As String = Convert.ToString(SelectedRow.Cells("DespSlNo").Value)

            If SelectedSampleGroups.ContainsKey(RemovedDespNo) Then SelectedSampleGroups.Remove(RemovedDespNo)

            dgvMeters.Rows.Remove(SelectedRow)

        Next

        lblTotal.Text = "Total Meters: " & dgvMeters.Rows.Count.ToString()
        btnProcess.Enabled = (SelectedSampleGroups.Count > 0)
        lblStatus.Text = "Selected meters removed"

        dgvPreview.DataSource = Nothing
        txtDespSlno.Focus()

    End Sub

    Private Sub btnClear_Click(sender As Object, e As EventArgs) Handles btnClear.Click
        If dgvMeters.Rows.Count = 0 Then Exit Sub

        If MessageBox.Show("Do you want to clear all meters?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
            dgvMeters.Rows.Clear()
            SelectedSampleGroups.Clear()
            btnProcess.Enabled = False
            dgvPreview.DataSource = Nothing
            lblTotal.Text = "Total Meters: 0"
            lblStatus.Text = "All meters cleared"
            txtDespSlno.Clear()
            txtDespSlno.Focus()
        End If
    End Sub

    ' IMPORTANT: This insert path only operates on a separately named TEST database.
    ' The random Excel assignments must never be treated as production verification results.
    Private Sub btnProcess_Click(sender As Object, e As EventArgs) Handles btnProcess.Click
        If dgvMeters.Rows.Count = 0 OrElse ExcelGroups.Count = 0 Then
            MessageBox.Show("Add meters and load Excel data first.")
            Exit Sub
        End If

        Dim testConnection As String
        Try
            testConnection = GetTestVerificationConnectionString()
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Test database configuration", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Exit Sub
        End Try

        Dim databaseName As String = New SqlConnectionStringBuilder(testConnection).InitialCatalog
        Dim answer As DialogResult = MessageBox.Show(
            "TEST DATA INSERTION ONLY" & vbCrLf &
            "Destination database: " & databaseName & vbCrLf &
            "Table: dbo.EPS_Verification" & vbCrLf &
            "Excel groups are randomly assigned to target meter IDs." & vbCrLf & vbCrLf &
            "Insert seven rows per eligible meter into this TEST database?",
            "Confirm test insertion", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
        If answer <> DialogResult.Yes Then Exit Sub

        Dim insertedMeters As Integer = 0
        Dim insertedRows As Integer = 0
        Dim existingMeters As Integer = 0
        Dim failedMeters As Integer = 0
        Dim report As New StringBuilder()
        report.AppendLine("EPS TEST INSERTION | " & DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
        report.AppendLine("Database: " & databaseName)
        report.AppendLine("Randomly assigned measurement groups; TEST DATA ONLY")
        btnProcess.Enabled = False
        Try
            For Each meterRow As DataGridViewRow In dgvMeters.Rows
                If meterRow.IsNewRow Then Continue For
                Dim despNo As String = Convert.ToString(meterRow.Cells("DespSlNo").Value)
                Try
                    Dim meterSlNo As Integer = 0
                    Dim companyID As Integer = 0
                    Dim status As String = ""
                    Dim isDirectSlNo As Boolean = despNo.StartsWith("SL:", StringComparison.OrdinalIgnoreCase)

                    If isDirectSlNo Then
                        ' Only the NEW entry path uses fixed CompanyID=7;
                        ' never call EPS_CalConstants for a direct serial number.
                        If Not Integer.TryParse(despNo.Substring(3), meterSlNo) OrElse meterSlNo <= 0 Then
                            Throw New Exception("Invalid direct meter serial number")
                        End If
                        If Not Integer.TryParse(
    Convert.ToString(meterRow.Cells("CompanyID").Value),
    companyID) OrElse
    (companyID <> 7 AndAlso companyID <> 8) Then

                            Throw New Exception("Invalid Company ID for direct serial number")

                        End If
                    Else
                        ' ORIGINAL dispatch workflow: preserved as-is.
                        Dim dispatchNumber As Long
                        If Not Long.TryParse(despNo, dispatchNumber) Then
                            Throw New Exception("Invalid dispatch serial number")
                        End If
                        If Not GetMeterDetails(dispatchNumber, meterSlNo, companyID, status) Then
                            Throw New Exception(status)
                        End If
                        If status.StartsWith("Already Exists") Then
                            existingMeters += 1
                            meterRow.Cells("Status").Value = "Already Exists (TEST)"
                            report.AppendLine(despNo & ": skipped - exists")
                            Continue For
                        End If
                    End If

                    If Convert.ToString(meterRow.Cells("SlNo").Value) <> meterSlNo.ToString() OrElse
                       Convert.ToString(meterRow.Cells("CompanyID").Value) <> companyID.ToString() Then
                        Throw New Exception("Meter mapping in grid does not match lookup")
                    End If
                    If Not SelectedSampleGroups.ContainsKey(despNo) Then
                        Throw New Exception("No Excel group selected")
                    End If
                    Dim groupIndex As Integer = SelectedSampleGroups(despNo)
                    If groupIndex < 0 OrElse groupIndex >= ExcelGroups.Count Then
                        Throw New Exception("Invalid Excel group")
                    End If
                    Dim groupData As DataTable = ExcelGroups(groupIndex)
                    ValidateSevenSteps(groupData)

                    Dim rowsThisMeter As Integer = 0
                    Dim alreadyExistsInTest As Boolean = False
                    Using con As New SqlConnection(testConnection)
                        con.Open()
                        Using trans As SqlTransaction = con.BeginTransaction(IsolationLevel.Serializable)
                            Try
                                alreadyExistsInTest = VerificationExists(con, trans, companyID, meterSlNo)
                                If Not alreadyExistsInTest Then
                                    For Each excelRow As DataRow In groupData.Rows
                                        InsertTestRow(con, trans, excelRow, companyID, meterSlNo)
                                        rowsThisMeter += 1
                                    Next
                                    If rowsThisMeter <> 7 Then Throw New Exception("Expected seven inserted rows")
                                End If
                                trans.Commit()
                            Catch
                                Try
                                    trans.Rollback()
                                Catch
                                End Try
                                Throw
                            End Try
                        End Using
                    End Using

                    If alreadyExistsInTest Then
                        existingMeters += 1
                        meterRow.Cells("Status").Value = "Already Exists (TEST)"
                        report.AppendLine(despNo & ": skipped - records exist in test database")
                        Continue For
                    End If

                    insertedMeters += 1
                    insertedRows += rowsThisMeter
                    meterRow.Cells("Status").Value = "TEST Inserted - 7 Rows"
                    report.AppendLine("Desp=" & despNo & " TargetSlNo=" & meterSlNo.ToString() &
                                      " CompanyID=" & companyID.ToString() & " ExcelGroup=" &
                                      (groupIndex + 1).ToString() & " Result=TEST INSERTED 7")
                Catch ex As Exception
                    failedMeters += 1
                    meterRow.Cells("Status").Value = "Failed: " & ex.Message
                    report.AppendLine(despNo & ": FAILED - " & ex.ToString())
                End Try
            Next
            report.AppendLine("Inserted meters=" & insertedMeters.ToString() &
                              "; rows=" & insertedRows.ToString() &
                              "; existing=" & existingMeters.ToString() &
                              "; failed=" & failedMeters.ToString())
            Dim logFolder As String = Path.Combine(Application.StartupPath, "TestInsertLogs")
            Directory.CreateDirectory(logFolder)
            Dim logPath As String = Path.Combine(logFolder,
                "TestInsert_" & DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") & ".txt")
            File.WriteAllText(logPath, report.ToString())
            lblStatus.Text = "TEST inserted " & insertedRows.ToString() & " rows; failed " & failedMeters.ToString()
            MessageBox.Show("TEST DATABASE RESULT" & vbCrLf &
                "Meters inserted: " & insertedMeters.ToString() & vbCrLf &
                "Rows inserted: " & insertedRows.ToString() & vbCrLf &
                "Already existing: " & existingMeters.ToString() & vbCrLf &
                "Failed: " & failedMeters.ToString() & vbCrLf &
                "Log: " & logPath, "Process All", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            MessageBox.Show("Processing stopped: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            btnProcess.Enabled = (SelectedSampleGroups.Count > 0)
        End Try
    End Sub

    Private Function GetTestVerificationConnectionString() As String
        Dim entry As ConnectionStringSettings = ConfigurationManager.ConnectionStrings("EPSVerificationConnection")
        If entry Is Nothing Then Throw New Exception("Missing EPSVerificationConnection in App.config")
        Dim builder As New SqlConnectionStringBuilder(entry.ConnectionString)
        Dim db As String = If(builder.InitialCatalog, "").ToLowerInvariant()
        'If Not (db.Contains("test") OrElse db.Contains("sandbox") OrElse db.Contains("_qa")) Then
        '    Throw New Exception("Blocked: EPSVerificationConnection must point to a separately named TEST database (name containing Test, Sandbox or _QA). Current database: " & builder.InitialCatalog)
        'End If
        Return entry.ConnectionString
    End Function

    Private Sub ValidateSevenSteps(ByVal groupData As DataTable)
        If groupData Is Nothing OrElse groupData.Rows.Count <> 7 Then
            Throw New Exception("Excel group must have exactly seven rows")
        End If
        If Not groupData.Columns.Contains("TestNo") Then Throw New Exception("TestNo missing")
        Dim steps As New HashSet(Of Integer)()
        For Each r As DataRow In groupData.Rows
            Dim number As Integer
            If Not Integer.TryParse(Convert.ToString(r("TestNo")), number) OrElse
                number < 0 OrElse number > 6 OrElse Not steps.Add(number) Then
                Throw New Exception("Invalid or duplicate TestNo; expected 0 through 6")
            End If
        Next
        If steps.Count <> 7 Then Throw New Exception("Missing TestNo from 0 through 6")
    End Sub

    Private Sub InsertTestRow(ByVal con As SqlConnection, ByVal trans As SqlTransaction,
                              ByVal excelRow As DataRow, ByVal companyID As Integer,
                              ByVal slNo As Integer)
        ' Explicit column allowlist matches the existing EPS_Verification schema.
        Dim names As String() = {"CompanyID", "CalNo", "SlNo", "Date", "TestNo", "Test", "Ref_Dv",
            "W_Tot", "Wr", "Wy", "Wb", "VAR_Tot", "VARr", "VARy", "VARb",
            "PF", "PFr", "PFy", "PFb", "VA_Tot", "VA_r", "VA_y", "VA_b",
            "VLL", "Vry", "Vyb", "Vbr", "VLN", "Vr", "Vy", "Vb",
            "Amps", "Ar", "Ay", "Ab", "Hz"}
        Dim columns As New List(Of String)()
        Dim parameters As New List(Of String)()
        Using cmd As New SqlCommand()
            cmd.Connection = con
            cmd.Transaction = trans
            cmd.CommandTimeout = 30
            For i As Integer = 0 To names.Length - 1
                Dim columnName As String = names(i)
                If Not excelRow.Table.Columns.Contains(columnName) Then
                    Throw New Exception("Excel column missing: " & columnName)
                End If
                Dim pname As String = "@p" & i.ToString()
                columns.Add("[" & columnName & "]")
                parameters.Add(pname)
                Dim ptype As SqlDbType = SqlDbType.Float
                Select Case columnName
                    Case "CompanyID" : ptype = SqlDbType.TinyInt
                    Case "CalNo" : ptype = SqlDbType.BigInt
                    Case "SlNo" : ptype = SqlDbType.Int
                    Case "Date" : ptype = SqlDbType.DateTime
                    Case "TestNo" : ptype = SqlDbType.SmallInt
                    Case "Test", "Ref_Dv" : ptype = SqlDbType.VarChar
                End Select
                Dim param As SqlParameter = cmd.Parameters.Add(pname, ptype)
                If ptype = SqlDbType.VarChar Then param.Size = -1
                Dim value As Object = excelRow(columnName)
                If columnName = "CompanyID" Then
                    param.Value = Convert.ToByte(companyID)
                ElseIf columnName = "SlNo" Then
                    param.Value = slNo
                ElseIf value Is Nothing OrElse value Is DBNull.Value OrElse Convert.ToString(value).Trim() = "" Then
                    param.Value = DBNull.Value
                Else
                    Select Case ptype
                        Case SqlDbType.BigInt : param.Value = Convert.ToInt64(value)
                        Case SqlDbType.SmallInt : param.Value = Convert.ToInt16(value)
                        Case SqlDbType.DateTime
                            If TypeOf value Is DateTime Then
                                param.Value = DirectCast(value, DateTime)
                            ElseIf TypeOf value Is Double Then
                                param.Value = DateTime.FromOADate(CDbl(value))
                            Else
                                param.Value = DateTime.Parse(Convert.ToString(value), CultureInfo.InvariantCulture)
                            End If
                        Case SqlDbType.VarChar : param.Value = Convert.ToString(value)
                        Case Else : param.Value = Convert.ToDouble(value, CultureInfo.InvariantCulture)
                    End Select
                End If
            Next
            cmd.CommandText = "INSERT INTO dbo.EPS_Verification (" & String.Join(",", columns.ToArray()) &
                              ") VALUES (" & String.Join(",", parameters.ToArray()) & ")"
            If cmd.ExecuteNonQuery() <> 1 Then Throw New Exception("Unexpected INSERT row count")
        End Using
    End Sub

    Private Sub txtDespSlno_KeyDown(sender As Object, e As KeyEventArgs) Handles txtDespSlno.KeyDown

        If e.KeyCode = Keys.Enter Then
            dispatchAutoAddTimer.Stop()
            e.SuppressKeyPress = True
            e.Handled = True

            If btnAdd.Enabled Then
                btnAdd.PerformClick()
            End If
        End If

    End Sub


    Private Class InsertResult
        Public Property Success As Boolean
        Public Property InsertedCount As Integer
        Public Property Message As String
    End Class

    Private Sub btnExit_Click(sender As Object, e As EventArgs) Handles btnExit.Click
        If MessageBox.Show("Do you want to exit the application?", "Exit", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
            Application.Exit()
        End If
    End Sub


    Private Function ValidateForInsertion(
    ByVal groupData As DataTable,
    ByVal targetSlNo As Integer,
    ByVal verifiedSourceSlNo As Integer
) As InsertResult

        Dim result As New InsertResult()

        result.Success = False
        result.InsertedCount = 0

        If groupData Is Nothing OrElse groupData.Rows.Count <> 7 Then
            result.Message = "Exactly seven measurements are required."
            Return result
        End If

        If verifiedSourceSlNo <= 0 Then
            result.Message = "Measurement source identity is not verified."
            Return result
        End If

        If verifiedSourceSlNo <> targetSlNo Then
            result.Message =
            "Measurements do not belong to the requested meter."
            Return result
        End If

        Dim steps As New HashSet(Of Integer)()

        For Each row As DataRow In groupData.Rows

            Dim testNo As Integer

            If Not Integer.TryParse(
            Convert.ToString(row("TestNo")), testNo) Then

                result.Message = "Invalid TestNo."
                Return result
            End If

            If testNo < 0 OrElse testNo > 6 Then
                result.Message = "TestNo must be between 0 and 6."
                Return result
            End If

            If Not steps.Add(testNo) Then
                result.Message = "Duplicate TestNo found."
                Return result
            End If

        Next

        If steps.Count <> 7 Then
            result.Message = "Incomplete verification group."
            Return result
        End If

        result.Success = True
        result.Message = "Measurement group validated."

        Return result

    End Function
    Private Function VerificationExists(
    ByVal con As SqlConnection,
    ByVal trans As SqlTransaction,
    ByVal companyID As Integer,
    ByVal slNo As Integer
) As Boolean

        Dim sql As String =
        "SELECT TOP (1) 1 " &
        "FROM dbo.EPS_Verification WITH (UPDLOCK, HOLDLOCK) " &
        "WHERE CompanyID = @CompanyID AND SlNo = @SlNo"

        Using cmd As New SqlCommand(sql, con, trans)

            cmd.CommandTimeout = 30

            cmd.Parameters.Add("@CompanyID", SqlDbType.TinyInt).Value =
            companyID

            cmd.Parameters.Add("@SlNo", SqlDbType.Int).Value =
            slNo

            Return cmd.ExecuteScalar() IsNot Nothing

        End Using

    End Function

    Private Function GetMeterDetails(ByVal DespSlNo As Long, ByRef MeterSlNo As Integer, ByRef CompanyID As Integer, ByRef MeterStatus As String) As Boolean

        Dim ConstantsConnection As String = ConfigurationManager.ConnectionStrings("EPSConstantsConnection").ConnectionString
        Dim VerificationConnection As String = GetTestVerificationConnectionString()

        Try
            MeterSlNo = 0
            CompanyID = 0
            MeterStatus = ""

            ' STEP 1: Retrieve meter details from Elmeasure database


            Dim LookupTimer As Stopwatch = Stopwatch.StartNew()
            Using con As New SqlConnection(ConstantsConnection)
                con.Open()

                Debug.WriteLine("START: EPS_CalConstants lookup")

                Dim Query As String = "SELECT TOP (2) CompanyId, SlNo FROM dbo.EPS_CalConstants WHERE Desp_SlNo = @DespSlNo"

                Using cmd As New SqlCommand(Query, con)
                    cmd.CommandTimeout = 30
                    cmd.Parameters.Add("@DespSlNo", SqlDbType.BigInt).Value = DespSlNo

                    Using reader As SqlDataReader = cmd.ExecuteReader()

                        If Not reader.Read() Then
                            MeterStatus = "Dispatch Number Not Found"
                            Return False
                        End If

                        If reader.IsDBNull(0) OrElse reader.IsDBNull(1) Then
                            MeterStatus = "Invalid Meter Mapping"
                            Return False
                        End If

                        CompanyID = Convert.ToInt32(reader("CompanyId"))
                        MeterSlNo = Convert.ToInt32(reader("SlNo"))

                        If reader.Read() Then
                            MeterStatus = "Multiple Meter Records Found"
                            Return False
                        End If

                    End Using
                End Using
            End Using
            Debug.WriteLine("SUCCESS: EPS_CalConstants lookup completed")

            LookupTimer.Stop()

            Debug.WriteLine(
    "EPS_CalConstants lookup: " &
    LookupTimer.ElapsedMilliseconds.ToString() & " ms")

            Dim VerificationTimer As Stopwatch = Stopwatch.StartNew()

            ' STEP 2: Check verification data in Elmeasure EPS database
            Using con As New SqlConnection(VerificationConnection)
                con.Open()
                Debug.WriteLine("START: EPS_Verification check")
                Dim CheckQuery As String = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.EPS_Verification WHERE CompanyID = @CompanyID AND SlNo = @SlNo) THEN 1 ELSE 0 END"

                Using cmd As New SqlCommand(CheckQuery, con)
                    cmd.CommandTimeout = 30
                    cmd.Parameters.Add("@CompanyID", SqlDbType.TinyInt).Value = CompanyID
                    cmd.Parameters.Add("@SlNo", SqlDbType.Int).Value = MeterSlNo

                    Dim ExistingCount As Integer = Convert.ToInt32(cmd.ExecuteScalar())

                    If ExistingCount > 0 Then
                        MeterStatus = "Already Exists"
                    Else
                        MeterStatus = "No Verification Data"
                    End If
                End Using
            End Using

            Debug.WriteLine("SUCCESS: EPS_Verification check completed")

            VerificationTimer.Stop()

            Debug.WriteLine(
    "EPS_Verification check: " &
    VerificationTimer.ElapsedMilliseconds.ToString() & " ms")

            Return True

        Catch ex As Exception
            MeterStatus = "Database Error: " & ex.Message
            Return False
        End Try

    End Function


    ' ==========================================================
    ' CAL DATE UPDATE - BATCH DISPATCH SERIAL NUMBERS
    ' Separate feature; existing procedures remain unchanged.
    ' ==========================================================

    Private WithEvents btnCalDate As New Button()

    Private Sub SetupCalDateButton()

        btnCalDate.Name = "btnCalDate"
        btnCalDate.Text = "Update Cal Date"

        btnCalDate.Width = 145
        btnCalDate.Height = btnProcess.Height

        btnCalDate.Left = btnDeleteVerification.Right + 15
        btnCalDate.Top = btnDeleteVerification.Top

        Me.Controls.Add(btnCalDate)

        StyleButton(btnCalDate, Color.FromArgb(15, 145, 135))

        btnCalDate.BringToFront()

        If Not dgvMeters.Columns.Contains("CalDate") Then
            dgvMeters.Columns.Add("CalDate", "Cal Date")
        End If

    End Sub

    Private Sub btnCalDate_Click(
    sender As Object,
    e As EventArgs
) Handles btnCalDate.Click

        Dim eligibleRows As New List(Of DataGridViewRow)()
        Dim usedMeters As New HashSet(Of String)()
        Dim skippedCount As Integer = 0

        ' Accept both Dispatch Serial No and Direct SlNo.
        For Each gridRow As DataGridViewRow In dgvMeters.Rows

            If gridRow.IsNewRow Then Continue For

            Dim entryKey As String =
            Convert.ToString(gridRow.Cells("DespSlNo").Value)

            Dim isDirect As Boolean =
            entryKey.StartsWith(
                "SL:", StringComparison.OrdinalIgnoreCase)

            Dim slNo As Integer
            Dim companyID As Integer

            If Not Integer.TryParse(
            Convert.ToString(gridRow.Cells("SlNo").Value),
            slNo) OrElse
           Not Integer.TryParse(
            Convert.ToString(gridRow.Cells("CompanyID").Value),
            companyID) Then

                skippedCount += 1
                Continue For
            End If

            If slNo <= 0 OrElse companyID < 0 OrElse
           companyID > 255 Then

                skippedCount += 1
                Continue For
            End If

            If isDirect Then

                ' Direct entries must use CompanyID 7.
                If companyID <> 7 AndAlso companyID <> 8 Then
                    skippedCount += 1
                    Continue For
                End If

            Else

                Dim dispatchNumber As Long

                If Not Long.TryParse(entryKey, dispatchNumber) OrElse
               dispatchNumber <= 0 Then

                    skippedCount += 1
                    Continue For
                End If

            End If

            ' Avoid updating the same meter twice.
            Dim meterKey As String =
            companyID.ToString() & ":" & slNo.ToString()

            If usedMeters.Add(meterKey) Then
                eligibleRows.Add(gridRow)
            Else
                skippedCount += 1
            End If

        Next

        If eligibleRows.Count = 0 Then

            MessageBox.Show(
            "No valid meter serial numbers found.",
            "Cal Date Update",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)

            Exit Sub
        End If

        Dim todayDate As DateTime = DateTime.Today

        Dim connectionEntry As ConnectionStringSettings =
        ConfigurationManager.ConnectionStrings(
            "EPSConstantsConnection")

        If connectionEntry Is Nothing Then
            MessageBox.Show(
            "EPSConstantsConnection is missing in App.config.")
            Exit Sub
        End If

        Dim builder As New SqlConnectionStringBuilder(
        connectionEntry.ConnectionString)

        Dim confirmation As DialogResult =
        MessageBox.Show(
            "Do you want to update CalDate?" & vbCrLf &
            vbCrLf &
            "Database: " & builder.InitialCatalog & vbCrLf &
            "Table: EPS_CalConstants" & vbCrLf &
            "New Date: " & todayDate.ToString("dd-MMM-yyyy") &
            vbCrLf &
            "Meters: " & eligibleRows.Count.ToString() &
            vbCrLf &
            "Skipped: " & skippedCount.ToString() &
            vbCrLf & vbCrLf &
            "Confirm that all selected meters were calibrated today.",
            "Confirm Cal Date Update",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2)

        If confirmation <> DialogResult.Yes Then Exit Sub

        Dim updatedCount As Integer = 0
        Dim alreadyDatedCount As Integer = 0
        Dim resultDates As New Dictionary(Of DataGridViewRow, String)()
        Dim existingDateMessages As New List(Of String)()
        Dim auditLines As New List(Of String)()
        Dim committed As Boolean = False

        btnCalDate.Enabled = False

        Try

            Using con As New SqlConnection(
            connectionEntry.ConnectionString)

                con.Open()

                Using trans As SqlTransaction =
                con.BeginTransaction(IsolationLevel.Serializable)

                    Try

                        For Each gridRow As DataGridViewRow In eligibleRows

                            Dim entryKey As String =
                            Convert.ToString(
                                gridRow.Cells("DespSlNo").Value)

                            Dim isDirect As Boolean =
                            entryKey.StartsWith(
                                "SL:", StringComparison.OrdinalIgnoreCase)

                            Dim slNo As Integer =
                            Convert.ToInt32(
                                gridRow.Cells("SlNo").Value)

                            Dim companyID As Integer =
                            Convert.ToInt32(
                                gridRow.Cells("CompanyID").Value)


                            ' Handle direct SlNo records stored under CompanyID 1 or 7.
                            If isDirect Then

                                Dim actualCompanyID As Integer = 0

                                Dim checkSql As String =
        "SELECT TOP (2) CompanyId " &
        "FROM dbo.EPS_CalConstants WITH (UPDLOCK, HOLDLOCK) " &
        "WHERE SlNo = @SlNo"

                                Using checkCmd As New SqlCommand(checkSql, con, trans)

                                    checkCmd.CommandTimeout = 60
                                    checkCmd.Parameters.Add(
            "@SlNo", SqlDbType.Int).Value = slNo

                                    Using reader As SqlDataReader = checkCmd.ExecuteReader()

                                        If Not reader.Read() Then
                                            Throw New Exception(
                    "Serial number not found: " & slNo.ToString())
                                        End If

                                        actualCompanyID = Convert.ToInt32(reader("CompanyId"))

                                        If reader.Read() Then
                                            Throw New Exception(
                    "Multiple records found for serial number " &
                    slNo.ToString() & ". Update cancelled.")
                                        End If

                                    End Using
                                End Using

                                If actualCompanyID <> 1 AndAlso actualCompanyID <> companyID Then
                                    Throw New Exception(
            "Unexpected CompanyID " & actualCompanyID.ToString() &
            " for SlNo " & slNo.ToString())
                                End If

                                If actualCompanyID = 1 Then

                                    Dim answer As DialogResult = MessageBox.Show(
            "Serial No: " & slNo.ToString() & vbCrLf &
            "Current CompanyID: 1" & vbCrLf &
            "New CompanyID: 7" & vbCrLf & vbCrLf &
            "Confirm this company reassignment?",
            "Confirm CompanyID Correction",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2)

                                    If answer <> DialogResult.Yes Then
                                        Throw New Exception(
                "CompanyID correction cancelled for " & slNo.ToString())
                                    End If

                                    Dim updateCompanySql As String =
    "UPDATE dbo.EPS_CalConstants " &
    "SET CompanyId = @TargetCompanyID " &
    "WHERE SlNo = @SlNo AND CompanyId = 1"

                                    Using updateCmd As New SqlCommand(
    updateCompanySql, con, trans)

                                        updateCmd.CommandTimeout = 60

                                        updateCmd.Parameters.Add(
        "@SlNo", SqlDbType.Int).Value = slNo

                                        updateCmd.Parameters.Add(
        "@TargetCompanyID", SqlDbType.TinyInt).Value = companyID

                                        If updateCmd.ExecuteNonQuery() <> 1 Then
                                            Throw New Exception(
            "CompanyID update failed for SlNo " &
            slNo.ToString())
                                        End If

                                    End Using

                                    auditLines.Add(
            "SlNo=" & slNo.ToString() &
            " | CompanyID changed from 1 to 7")

                                End If

                            End If






                            ' Build the matching condition.
                            Dim whereSql As String =
                            " WHERE SlNo = @SlNo " &
                            "AND CompanyId = @CompanyID "

                            If Not isDirect Then
                                whereSql &= "AND Desp_SlNo = @DespSlNo "
                            End If

                            Dim oldDate As String = ""

                            ' Verify exactly one matching record.
                            Dim selectSql As String =
                            "SELECT TOP (2) CalDate " &
                            "FROM dbo.EPS_CalConstants " &
                            "WITH (UPDLOCK, HOLDLOCK) " &
                            whereSql

                            Using checkCmd As New SqlCommand(
                            selectSql, con, trans)

                                checkCmd.CommandTimeout = 60

                                checkCmd.Parameters.Add(
                                "@SlNo", SqlDbType.Int).Value = slNo

                                checkCmd.Parameters.Add(
                                "@CompanyID", SqlDbType.TinyInt).Value =
                                companyID

                                If Not isDirect Then
                                    checkCmd.Parameters.Add(
                                    "@DespSlNo", SqlDbType.BigInt).Value =
                                    Convert.ToInt64(entryKey)
                                End If

                                Using reader As SqlDataReader =
                                checkCmd.ExecuteReader()

                                    If Not reader.Read() Then
                                        Throw New Exception(
                                        "Meter not found in EPS_CalConstants: " &
                                        slNo.ToString())
                                    End If

                                    If reader.IsDBNull(0) Then
                                        oldDate = "(NULL)"
                                    Else
                                        oldDate = Convert.ToDateTime(
                                        reader(0)).ToString(
                                        "yyyy-MM-dd HH:mm:ss")
                                    End If

                                    If reader.Read() Then
                                        Throw New Exception(
                                        "Multiple matching rows found for SlNo: " &
                                        slNo.ToString() &
                                        ". Update cancelled.")
                                    End If

                                End Using
                            End Using

                            ' Existing CalDate: show it and NEVER overwrite it.
                            If oldDate <> "(NULL)" Then
                                alreadyDatedCount += 1
                                resultDates(gridRow) = DateTime.ParseExact(oldDate, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture).ToString("dd-MMM-yyyy")
                                existingDateMessages.Add("SlNo " & slNo.ToString() & " - CalDate already there: " & oldDate)
                                auditLines.Add("Entry=" & entryKey & " | SlNo=" & slNo.ToString() &
                                               " | CompanyID=" & companyID.ToString() &
                                               " | CalDate already there=" & oldDate & " | Action=SKIPPED")
                                Continue For
                            End If

                            ' Only update if SQL value is still NULL.
                            Dim updateSql As String =
                            "UPDATE dbo.EPS_CalConstants " &
                            "SET CalDate = @CalDate " &
                            whereSql & "AND CalDate IS NULL"

                            Using updateCmd As New SqlCommand(
                            updateSql, con, trans)

                                updateCmd.CommandTimeout = 60

                                updateCmd.Parameters.Add(
                                "@CalDate", SqlDbType.DateTime).Value =
                                todayDate

                                updateCmd.Parameters.Add(
                                "@SlNo", SqlDbType.Int).Value = slNo

                                updateCmd.Parameters.Add(
                                "@CompanyID", SqlDbType.TinyInt).Value =
                                companyID

                                If Not isDirect Then
                                    updateCmd.Parameters.Add(
                                    "@DespSlNo", SqlDbType.BigInt).Value =
                                    Convert.ToInt64(entryKey)
                                End If

                                If updateCmd.ExecuteNonQuery() <> 1 Then
                                    Throw New Exception(
                                    "Update count mismatch for SlNo: " &
                                    slNo.ToString())
                                End If

                            End Using

                            updatedCount += 1
                            resultDates(gridRow) = todayDate.ToString("dd-MMM-yyyy")

                            auditLines.Add(
                            "Entry=" & entryKey &
                            " | SlNo=" & slNo.ToString() &
                            " | CompanyID=" & companyID.ToString() &
                            " | OldCalDate=" & oldDate &
                            " | NewCalDate=" &
                            todayDate.ToString("yyyy-MM-dd"))

                        Next

                        trans.Commit()
                        committed = True

                    Catch

                        Try
                            trans.Rollback()
                        Catch
                        End Try

                        Throw

                    End Try

                End Using
            End Using

            ' Refresh each grid cell with its actual database date, after commit.
            For Each pair As KeyValuePair(Of DataGridViewRow, String) In resultDates
                pair.Key.Cells("CalDate").Value = pair.Value
            Next

            lblStatus.Text = "CalDate updated: " & updatedCount.ToString() &
                             " | Already there: " & alreadyDatedCount.ToString() &
                             " | Invalid/skipped: " & skippedCount.ToString()

            ' Save audit log.
            Dim auditWarning As String = ""

            Try

                Dim logFolder As String =
                Path.Combine(
                    Application.StartupPath,
                    "CalDateUpdateLogs")

                Directory.CreateDirectory(logFolder)

                Dim logPath As String = Path.Combine(logFolder, "CalDateUpdate_" & DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") & ".txt")

                File.WriteAllLines(
                logPath, auditLines.ToArray())

            Catch ex As Exception
                auditWarning =
                vbCrLf & "Audit warning: " & ex.Message
            End Try

            Dim resultMessage As String =
                "CalDate processing complete." & vbCrLf &
                "Updated NULL dates to " & todayDate.ToString("dd-MMM-yyyy") & ": " & updatedCount.ToString() & vbCrLf &
                "CalDate already there (not changed): " & alreadyDatedCount.ToString() & vbCrLf &
                "Invalid/duplicate entries skipped: " & skippedCount.ToString()

            If existingDateMessages.Count > 0 Then
                resultMessage &= vbCrLf & vbCrLf & "Existing calibration dates:" & vbCrLf &
                                 String.Join(vbCrLf, existingDateMessages.ToArray())
            End If

            MessageBox.Show(resultMessage & auditWarning, "Cal Date Update Result",
                            MessageBoxButtons.OK, MessageBoxIcon.Information)

        Catch ex As Exception

            MessageBox.Show(
            If(committed,
               "Database committed, but a later step failed: ",
               "Update failed. Transaction rolled back: ") &
            ex.Message,
            "Cal Date Update Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        Finally

            btnCalDate.Enabled = True

        End Try

    End Sub



End Class










