using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Rent_A_Car_App_Gio_Cavo_Serdar
{
    // Dagoverzicht: alle ophalingen en terugbrengingen op een gekozen dag.
    // Zelfde opzet als de andere staffschermen: titel, lichte achtergrond en een
    // witte kaart met een nette tabel.
    public class DayOverviewControl : UserControl
    {
        private static readonly Color Ink = Color.FromArgb(17, 24, 39);
        private static readonly Color Muted = Color.FromArgb(107, 114, 128);
        private static readonly Color Border = Color.FromArgb(229, 231, 235);
        private static readonly Color Accent = Color.FromArgb(37, 99, 235);

        private readonly DateTimePicker dtpDay;
        private readonly Label lblSummary;
        private readonly DataGridView grid;
        private bool ready = false;

        public DayOverviewControl()
        {
            BackColor = Color.FromArgb(243, 244, 246);
            Dock = DockStyle.Fill;

            grid = buildGrid();

            dtpDay = new DateTimePicker
            {
                Format = DateTimePickerFormat.Long,
                Width = 240,
                Value = DateTime.Today,
                Font = new Font("Segoe UI", 10F),
                Margin = new Padding(8, 3, 6, 0)
            };
            Button btnPrev = navButton("‹", 34, false);
            Button btnNext = navButton("›", 34, false);
            Button btnToday = navButton("Vandaag", 92, true);
            lblSummary = new Label { AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), Margin = new Padding(16, 9, 0, 0) };

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0, 10, 0, 0) };
            toolbar.Controls.AddRange(new Control[] { btnPrev, dtpDay, btnNext, btnToday, lblSummary });

            var header = new Label { Text = "Dagoverzicht", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 18F, FontStyle.Bold), ForeColor = Ink };

            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
            card.Paint += (s, e) => { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1); };
            card.Controls.Add(grid);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(toolbar, 0, 1);
            layout.Controls.Add(card, 0, 2);

            var root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24) };
            root.Controls.Add(layout);
            Controls.Add(root);

            btnPrev.Click += (s, e) => dtpDay.Value = dtpDay.Value.AddDays(-1);
            btnNext.Click += (s, e) => dtpDay.Value = dtpDay.Value.AddDays(1);
            btnToday.Click += (s, e) => dtpDay.Value = DateTime.Today;
            dtpDay.ValueChanged += (s, e) => { if (ready) loadData(); };
            VisibleChanged += (s, e) => { if (ready && Visible) loadData(); };
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode) return;
            ready = true;
            loadData();
        }

        private DataGridView buildGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                RowTemplate = { Height = 30 }
            };
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 251);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(75, 85, 99);
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 40;
            g.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            g.DefaultCellStyle.SelectionForeColor = Ink;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 250, 251);
            return g;
        }

        private Button navButton(string text, int width, bool primary)
        {
            var b = new Button
            {
                Text = text,
                Size = new Size(width, 32),
                Margin = new Padding(0, 3, 6, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? Accent : Color.White,
                ForeColor = primary ? Color.White : Ink,
                Font = new Font("Segoe UI", 9.5F, primary ? FontStyle.Bold : FontStyle.Regular),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            if (primary) { b.FlatAppearance.BorderSize = 0; b.FlatAppearance.MouseOverBackColor = Color.FromArgb(29, 78, 216); }
            else { b.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219); b.FlatAppearance.BorderSize = 1; }
            return b;
        }

        private void loadData()
        {
            string day = "'" +
                dtpDay.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "'";

            string sql =
                "SELECT r.ID AS `Nr`, TIME_FORMAT(r.Date_Started, '%H:%i') AS `Tijd`, 'Ophalen' AS `Soort`, " +
                "CONCAT(u.Name, ' ', u.LastName) AS `Klant`, " +
                "CONCAT(c.Brand, ' ', c.Model, ' (', c.License_Plate, ')') AS `Auto`, r.Status AS `Status` " +
                "FROM rental r JOIN user u ON u.ID = r.UserID JOIN car c ON c.ID = r.CarID " +
                "WHERE DATE(r.Date_Started) = " + day + " AND r.Status <> 'cancelled' " +
                "UNION ALL " +
                "SELECT r.ID, TIME_FORMAT(r.Date_Planned_Ending, '%H:%i'), 'Terugbrengen', " +
                "CONCAT(u.Name, ' ', u.LastName), " +
                "CONCAT(c.Brand, ' ', c.Model, ' (', c.License_Plate, ')'), r.Status " +
                "FROM rental r JOIN user u ON u.ID = r.UserID JOIN car c ON c.ID = r.CarID " +
                "WHERE DATE(r.Date_Planned_Ending) = " + day + " AND r.Status <> 'cancelled' " +
                "ORDER BY `Tijd`, `Soort`";

            try
            {
                DataTable table = DBHelper.getdataTable(sql);

                foreach (DataRow row in table.Rows)
                {
                    row["Status"] = StatusText.Rental(Convert.ToString(row["Status"]));
                }

                grid.DataSource = table;

                if (grid.Columns.Contains("Nr")) grid.Columns["Nr"].FillWeight = 30;
                if (grid.Columns.Contains("Tijd")) grid.Columns["Tijd"].FillWeight = 45;
                if (grid.Columns.Contains("Soort")) grid.Columns["Soort"].FillWeight = 65;

                int pickUps = 0;
                int returns = 0;
                foreach (DataRow row in table.Rows)
                {
                    if (row["Soort"].ToString() == "Ophalen") pickUps++;
                    else returns++;
                }

                lblSummary.Text = pickUps + " ophaling(en)   ·   " + returns + " terugbrenging(en)";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "De reserveringen konden niet worden geladen: " + ex.Message,
                    "Dagoverzicht", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
