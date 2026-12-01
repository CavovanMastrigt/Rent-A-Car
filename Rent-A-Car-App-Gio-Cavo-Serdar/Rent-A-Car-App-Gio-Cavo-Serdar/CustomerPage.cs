using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Rent_A_Car_App_Gio_Cavo_Serdar
{
    public partial class CustomerPage : UserControl
    {
        private readonly Color backgroundColor = Color.FromArgb(243, 244, 246);
        private readonly Color darkColor = Color.FromArgb(31, 41, 55);
        private readonly Color mutedColor = Color.FromArgb(107, 114, 128);
        private readonly Color blueColor = Color.FromArgb(37, 99, 235);

        private CarInfo selectedCar;
        private DateTimePicker startDatePicker;
        private DateTimePicker endDatePicker;
        private CheckedListBox optionsList;
        private Label totalPriceLabel;

        public CustomerPage()
        {
            InitializeComponent();

            if (DBHelper.loggedinuserid <= 0 ||
                AuthHelper.loggedinroleid != AuthHelper.RoleCustomer)
            {
                MessageBox.Show(
                    "Deze pagina is alleen beschikbaar voor ingelogde klanten.",
                    "Geen toegang",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            showOverview();
        }

        private const int carPageSize = 8;
        private int carPageOffset = 0;

        private void showOverview()
        {
            clearPage();

            Panel pagePanel = createPagePanel();

            Panel headerPanel = createHeader(
                "Vind jouw ideale huurauto",
                "Bekijk beschikbare auto's en maak direct een reservering.");

            FlowLayoutPanel carsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 10, 0, 10),
                BackColor = Color.Transparent
            };

            List<CarInfo> cars = loadAvailableCars();

            if (cars.Count == 0)
            {
                carsPanel.Controls.Add(createMessageLabel(
                    "Er zijn momenteel geen beschikbare auto's."));
            }
            else
            {
                foreach (CarInfo car in cars)
                {
                    carsPanel.Controls.Add(createCarCard(car));
                }
            }

            pagePanel.Controls.Add(carsPanel);
            pagePanel.Controls.Add(buildPager(cars.Count));

            Panel banner = createVerificationBanner();
            if (banner != null)
            {
                pagePanel.Controls.Add(banner);
            }

            pagePanel.Controls.Add(headerPanel);
            Controls.Add(pagePanel);
        }

        // Shows an ID-verification notice above the car overview until the customer
        // is verified (user story 8).
        private Panel createVerificationBanner()
        {
            string status = VerificationHelper.GetStatus(DBHelper.loggedinuserid);
            if (status == VerificationHelper.StatusVerified)
            {
                return null;
            }

            Color bg;
            string message;
            bool showButton = true;
            if (status == VerificationHelper.StatusPending)
            {
                bg = Color.FromArgb(254, 249, 195);
                message = "Je ID-kaart is in behandeling. Je kunt pas een auto huren nadat deze is goedgekeurd.";
                showButton = false;
            }
            else if (status == VerificationHelper.StatusFailed)
            {
                bg = Color.FromArgb(254, 226, 226);
                message = "Je ID-verificatie is afgekeurd. Upload een nieuwe ID-kaart om een auto te kunnen huren.";
            }
            else
            {
                bg = Color.FromArgb(254, 226, 226);
                message = "Je account is nog niet geverifieerd. Verifieer je ID-kaart om een auto te kunnen huren.";
            }

            Panel banner = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = bg, Padding = new Padding(16, 8, 16, 8) };
            Label label = new Label
            {
                Text = message,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 10F),
                ForeColor = darkColor
            };
            banner.Controls.Add(label);

            if (showButton)
            {
                Button verify = new Button
                {
                    Text = "Verifieer nu",
                    Dock = DockStyle.Right,
                    Width = 150,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = blueColor,
                    ForeColor = Color.White,
                    Cursor = Cursors.Hand
                };
                verify.FlatAppearance.BorderSize = 0;
                verify.Click += (s, e) =>
                {
                    if (PopupForm.show(FindForm(), new IdentityVerificationForm()) == DialogResult.OK)
                    {
                        showOverview();
                    }
                };
                banner.Controls.Add(verify);
                verify.BringToFront();
            }

            return banner;
        }

        private List<CarInfo> loadAvailableCars()
        {
            List<CarInfo> cars = new List<CarInfo>();

            try
            {
                DataTable table = DBHelper.getdataTable(@"
                    SELECT
                        ID,
                        License_Plate,
                        Brand,
                        Model,
                        Build_Date,
                        Daily_Price,
                        Car_Status,
                        Photo
                    FROM car
                    WHERE ID >= 1
                      AND LOWER(Car_Status) = 'active'
                    ORDER BY ID
                    LIMIT " + carPageSize + " OFFSET " + carPageOffset);

                foreach (DataRow row in table.Rows)
                {
                    cars.Add(new CarInfo
                    {
                        Id = Convert.ToInt32(row["ID"]),
                        LicensePlate = Convert.ToString(row["License_Plate"]),
                        Brand = Convert.ToString(row["Brand"]),
                        Model = Convert.ToString(row["Model"]),
                        BuildDate = formatDate(row["Build_Date"]),
                        DailyPrice = Convert.ToDecimal(row["Daily_Price"]),
                        Status = Convert.ToString(row["Car_Status"]),
                        Photo = row["Photo"] == DBNull.Value ? null : row["Photo"] as byte[]
                    });
                }
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    "De auto's konden niet worden geladen.\n\n" + exception.Message,
                    "Databasefout",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            return cars;
        }

        // Paginatiebalk onder het auto-overzicht: bladeren per 8 auto's.
        private Panel buildPager(int shownCount)
        {
            int total = countActiveCars();

            Panel pager = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 72,
                BackColor = Color.Transparent
            };

            int from = (total == 0 || shownCount == 0) ? 0 : carPageOffset + 1;
            int to = carPageOffset + shownCount;
            string text = total == 0
                ? "Geen auto's beschikbaar"
                : "Auto's " + from + " - " + to + " van " + total;

            Label info = createLabel(
                text,
                new Point(40, 26),
                new Font("Segoe UI", 10F),
                mutedColor);

            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.RightToLeft,
                Width = 320,
                Padding = new Padding(0, 16, 24, 0),
                WrapContents = false,
                BackColor = Color.Transparent
            };

            Button next = createButton(
                "Volgende >", new Size(140, 40), new Point(0, 0), blueColor, Color.White);
            next.Margin = new Padding(0);
            next.Enabled = carPageOffset + carPageSize < total;
            next.Click += (sender, e) =>
            {
                carPageOffset += carPageSize;
                showOverview();
            };

            Button prev = createButton(
                "< Vorige", new Size(140, 40), new Point(0, 0), Color.White, darkColor);
            prev.Margin = new Padding(12, 0, 0, 0);
            prev.Enabled = carPageOffset > 0;
            prev.Click += (sender, e) =>
            {
                carPageOffset = Math.Max(0, carPageOffset - carPageSize);
                showOverview();
            };

            buttons.Controls.Add(next);
            buttons.Controls.Add(prev);

            pager.Controls.Add(info);
            pager.Controls.Add(buttons);
            return pager;
        }

        private int countActiveCars()
        {
            try
            {
                return Convert.ToInt32(DBHelper.getScalar(
                    "SELECT COUNT(*) FROM car WHERE ID >= 1 AND LOWER(Car_Status) = 'active'"));
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private Panel createCarCard(CarInfo car)
        {
            Panel card = new Panel
            {
                Width = 285,
                Height = 365,
                Margin = new Padding(0, 0, 22, 22),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand
            };

            Panel imagePanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 145,
                BackColor = Color.Black,
                Cursor = Cursors.Hand
            };

            Label imageLabel = new Label
            {
                Dock = DockStyle.Fill,
                Text = "AFBEELDING",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(156, 163, 175),
                BackColor = Color.Black,
                Cursor = Cursors.Hand
            };

            Label brandLabel = createLabel(
                car.Brand,
                new Point(18, 163),
                new Font("Segoe UI", 10F, FontStyle.Bold),
                mutedColor);

            Label modelLabel = createLabel(
                car.Model,
                new Point(17, 183),
                new Font("Segoe UI", 16F, FontStyle.Bold),
                darkColor);

            Label informationLabel = new Label
            {
                AutoSize = false,
                Width = 245,
                Height = 68,
                Text =
                    "Kenteken: " + car.LicensePlate + Environment.NewLine +
                    "Bouwdatum: " + car.BuildDate,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(75, 85, 99),
                Location = new Point(18, 222),
                Cursor = Cursors.Hand
            };

            Label priceLabel = createLabel(
                formatPrice(car.DailyPrice) + " per dag",
                new Point(18, 295),
                new Font("Segoe UI", 11F, FontStyle.Bold),
                blueColor);

            Label statusLabel = createLabel(
                "Status: " + car.Status,
                new Point(18, 328),
                new Font("Segoe UI", 9F, FontStyle.Bold),
                Color.FromArgb(22, 163, 74));

            imagePanel.Controls.Add(imageLabel);
            showCarPhoto(imagePanel, car.Photo);
            card.Controls.Add(statusLabel);
            card.Controls.Add(priceLabel);
            card.Controls.Add(informationLabel);
            card.Controls.Add(modelLabel);
            card.Controls.Add(brandLabel);
            card.Controls.Add(imagePanel);

            addClickHandler(card, car);

            return card;
        }

        // Toont de foto van de auto in het zwarte afbeeldingsvak. Zonder foto
        // blijft de "AFBEELDING"-tekst staan.
        private void showCarPhoto(Panel imagePanel, byte[] photo)
        {
            if (photo == null || photo.Length == 0)
            {
                return;
            }

            try
            {
                Image image;
                using (MemoryStream stream = new MemoryStream(photo))
                using (Image loaded = Image.FromStream(stream))
                {
                    image = new Bitmap(loaded);
                }

                PictureBox pictureBox = new PictureBox
                {
                    Dock = DockStyle.Fill,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    BackColor = Color.Black,
                    Image = image,
                    Cursor = imagePanel.Cursor
                };

                imagePanel.Controls.Clear();
                imagePanel.Controls.Add(pictureBox);
            }
            catch (Exception)
            {
                // Bij een onleesbare foto blijft het standaardvak staan.
            }
        }

        private void addClickHandler(Control control, CarInfo car)
        {
            control.Click += (sender, e) => showCarDetails(car);

            foreach (Control child in control.Controls)
            {
                addClickHandler(child, car);
            }
        }

        private void showCarDetails(CarInfo car)
        {
            clearPage();

            Panel pagePanel = createPagePanel();

            Button backButton = createButton(
                "Terug naar auto's",
                new Size(170, 38),
                new Point(40, 30),
                Color.White,
                darkColor);

            backButton.Click += (sender, e) => showOverview();

            Panel imagePanel = new Panel
            {
                Width = 420,
                Height = 280,
                BackColor = Color.Black,
                Location = new Point(40, 95)
            };

            Label imageLabel = new Label
            {
                Dock = DockStyle.Fill,
                Text = "AFBEELDING",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(156, 163, 175),
                BackColor = Color.Black
            };

            imagePanel.Controls.Add(imageLabel);
            showCarPhoto(imagePanel, car.Photo);

            Label titleLabel = createLabel(
                car.Brand + " " + car.Model,
                new Point(510, 95),
                new Font("Segoe UI", 26F, FontStyle.Bold),
                darkColor);

            Label detailsLabel = new Label
            {
                AutoSize = false,
                Width = 500,
                Height = 220,
                Text =
                    "Kenteken: " + car.LicensePlate + Environment.NewLine +
                    "Merk: " + car.Brand + Environment.NewLine +
                    "Model: " + car.Model + Environment.NewLine +
                    "Bouwdatum: " + car.BuildDate + Environment.NewLine +
                    "Huurprijs: " + formatPrice(car.DailyPrice) + " per dag",
                Font = new Font("Segoe UI", 12F),
                ForeColor = Color.FromArgb(75, 85, 99),
                Location = new Point(510, 160)
            };

            Button rentButton = createButton(
                "Inhuren",
                new Size(150, 45),
                new Point(510, 385),
                blueColor,
                Color.White);

            rentButton.Click += (sender, e) => showReservationPage(car);

            pagePanel.Controls.Add(backButton);
            pagePanel.Controls.Add(imagePanel);
            pagePanel.Controls.Add(titleLabel);
            pagePanel.Controls.Add(detailsLabel);
            pagePanel.Controls.Add(rentButton);

            Controls.Add(pagePanel);
        }

        private void showReservationPage(CarInfo car)
        {
            selectedCar = car;
            clearPage();

            Panel pagePanel = createPagePanel();

            Button backButton = createButton(
                "Terug naar auto",
                new Size(160, 38),
                new Point(40, 25),
                Color.White,
                darkColor);

            backButton.Click += (sender, e) => showCarDetails(car);

            Label titleLabel = createLabel(
                "Auto reserveren",
                new Point(40, 80),
                new Font("Segoe UI", 24F, FontStyle.Bold),
                darkColor);

            Label carLabel = createLabel(
                car.Brand + " " + car.Model + " - " + formatPrice(car.DailyPrice) + " per dag",
                new Point(43, 125),
                new Font("Segoe UI", 11F, FontStyle.Bold),
                mutedColor);

            Label startLabel = createLabel(
                "Ophaalmoment",
                new Point(43, 180),
                new Font("Segoe UI", 10F, FontStyle.Bold),
                darkColor);

            startDatePicker = createDatePicker(
                new Point(40, 210),
                DateTime.Now.AddDays(1).Date.AddHours(9));

            Label endLabel = createLabel(
                "Terugbrengmoment",
                new Point(43, 265),
                new Font("Segoe UI", 10F, FontStyle.Bold),
                darkColor);

            endDatePicker = createDatePicker(
                new Point(40, 295),
                DateTime.Now.AddDays(2).Date.AddHours(9));

            Label optionsLabel = createLabel(
                "Extra opties",
                new Point(360, 180),
                new Font("Segoe UI", 10F, FontStyle.Bold),
                darkColor);

            optionsList = new CheckedListBox
            {
                Location = new Point(360, 210),
                Width = 300,
                Height = 150,
                Font = new Font("Segoe UI", 10F),
                CheckOnClick = true
            };

            loadOptions();

            optionsList.ItemCheck += (sender, e) =>
            {
                BeginInvoke(new Action(updateTotalPrice));
            };

            totalPriceLabel = createLabel(
                "Totaalprijs: " + formatPrice(car.DailyPrice),
                new Point(360, 380),
                new Font("Segoe UI", 14F, FontStyle.Bold),
                blueColor);

            Button reserveButton = createButton(
                "Reservering plaatsen",
                new Size(210, 45),
                new Point(40, 380),
                blueColor,
                Color.White);

            reserveButton.Click += (sender, e) => saveReservation();

            pagePanel.Controls.Add(backButton);
            pagePanel.Controls.Add(titleLabel);
            pagePanel.Controls.Add(carLabel);
            pagePanel.Controls.Add(startLabel);
            pagePanel.Controls.Add(startDatePicker);
            pagePanel.Controls.Add(endLabel);
            pagePanel.Controls.Add(endDatePicker);
            pagePanel.Controls.Add(optionsLabel);
            pagePanel.Controls.Add(optionsList);
            pagePanel.Controls.Add(totalPriceLabel);
            pagePanel.Controls.Add(reserveButton);

            Controls.Add(pagePanel);
            updateTotalPrice();
        }

        private void loadOptions()
        {
            try
            {
                DataTable table = DBHelper.getdataTable(@"
                    SELECT ID, Name, Description, Price
                    FROM extra_option
                    WHERE Is_Active = 1
                    ORDER BY Name");

                foreach (DataRow row in table.Rows)
                {
                    optionsList.Items.Add(new ExtraOption
                    {
                        Id = Convert.ToInt32(row["ID"]),
                        Name = Convert.ToString(row["Name"]),
                        Description = Convert.ToString(row["Description"]),
                        Price = Convert.ToDecimal(row["Price"])
                    });
                }
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    "De extra opties konden niet worden geladen.\n\n" + exception.Message,
                    "Databasefout",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void updateTotalPrice()
        {
            if (selectedCar == null || startDatePicker == null || endDatePicker == null)
            {
                return;
            }

            double rentalDays = Math.Ceiling(
                (endDatePicker.Value - startDatePicker.Value).TotalDays);

            if (rentalDays < 1)
            {
                rentalDays = 1;
            }

            decimal optionsPrice = 0;

            if (optionsList != null)
            {
                foreach (ExtraOption option in optionsList.CheckedItems)
                {
                    optionsPrice += option.Price;
                }
            }

            decimal totalPrice =
                selectedCar.DailyPrice * Convert.ToDecimal(rentalDays) + optionsPrice;

            totalPriceLabel.Text = "Totaalprijs: " + formatPrice(totalPrice);
        }

        private void saveReservation()
        {
            // User story 8: a customer whose ID is not verified cannot rent a car.
            if (!VerificationHelper.IsVerified(DBHelper.loggedinuserid))
            {
                MessageBox.Show(
                    "Je account is nog niet geverifieerd. Verifieer eerst je ID-kaart voordat je een auto huurt.",
                    "Niet geverifieerd",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            DateTime start = startDatePicker.Value;
            DateTime end = endDatePicker.Value;

            if (end <= start)
            {
                MessageBox.Show(
                    "Het terugbrengmoment moet na het ophaalmoment liggen.",
                    "Ongeldige periode",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            OpeningHours.Load();

            string openingHoursError = OpeningHours.Check(start, "Ophalen");

            if (openingHoursError == null)
            {
                openingHoursError = OpeningHours.Check(end, "Terugbrengen");
            }

            if (openingHoursError != null)
            {
                MessageBox.Show(
                    openingHoursError,
                    "Ongeldige tijd",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            try
            {
                if (!isCarAvailable(selectedCar.Id, start, end))
                {
                    MessageBox.Show(
                        "Deze auto is in deze periode niet meer beschikbaar.",
                        "Auto niet beschikbaar",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                decimal totalPrice = calculateTotalPrice(start, end);

                string insertSql =
                    "INSERT INTO rental " +
                    "(UserID, CarID, Price_Per_Day, Date_Started, Date_Planned_Ending, " +
                    "Date_Ended, notes, Status) VALUES (" +
                    DBHelper.loggedinuserid + ", " +
                    selectedCar.Id + ", " +
                    selectedCar.DailyPrice.ToString(CultureInfo.InvariantCulture) + ", " +
                    AuthHelper.sql(start.ToString("yyyy-MM-dd HH:mm:ss")) + ", " +
                    AuthHelper.sql(end.ToString("yyyy-MM-dd HH:mm:ss")) + ", " +
                    "NULL, " +
                    AuthHelper.sql("Totaalprijs: " + totalPrice.ToString(CultureInfo.InvariantCulture)) + ", " +
                    "'reserved')";

                DBHelper.RunSql(insertSql);

                // LAST_INSERT_ID() geldt per verbinding, en DBHelper opent voor elke
                // query een nieuwe verbinding. Daardoor gaf "SELECT LAST_INSERT_ID()"
                // hier 0 terug, waarna de insert in rental_option met Rental_ID = 0
                // op een foreign key-fout liep. We halen daarom het ID op van de
                // zojuist aangemaakte reservering.
                int rentalId = Convert.ToInt32(DBHelper.getScalar(
                    "SELECT MAX(ID) FROM rental WHERE UserID = " + DBHelper.loggedinuserid +
                    " AND CarID = " + selectedCar.Id +
                    " AND Date_Started = " +
                    AuthHelper.sql(start.ToString("yyyy-MM-dd HH:mm:ss"))));

                foreach (ExtraOption option in optionsList.CheckedItems)
                {
                    DBHelper.RunSql(
                        "INSERT INTO rental_option " +
                        "(Rental_ID, Option_ID, Option_Price) VALUES (" +
                        rentalId + ", " +
                        option.Id + ", " +
                        option.Price.ToString(CultureInfo.InvariantCulture) + ")");
                }

                MessageBox.Show(
                    "De reservering is succesvol opgeslagen.",
                    "Reservering bevestigd",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                showMyReservations();
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    "De reservering kon niet worden opgeslagen.\n\n" + exception.Message,
                    "Databasefout",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private bool isCarAvailable(int carId, DateTime start, DateTime end)
        {
            object result = DBHelper.getScalar(
                @"
                SELECT COUNT(*)
                FROM rental
                INNER JOIN car ON car.ID = rental.CarID
                WHERE rental.CarID = @CarID
                  AND rental.Status IN ('reserved', 'active')
                  AND rental.Date_Started < @EndDate
                  AND rental.Date_Planned_Ending > @StartDate
                  AND car.Car_Status = 'active'
                  AND car.Archived = 0",
                new Dictionary<string, object>
                {
                    { "@CarID", carId },
                    { "@EndDate", end },
                    { "@StartDate", start }
                });

            return Convert.ToInt32(result) == 0;
        }


        private decimal calculateTotalPrice(DateTime start, DateTime end)
        {
            decimal days = Convert.ToDecimal(Math.Ceiling(
                (end - start).TotalDays));

            decimal optionsPrice = 0;

            foreach (ExtraOption option in optionsList.CheckedItems)
            {
                optionsPrice += option.Price;
            }

            return selectedCar.DailyPrice * days + optionsPrice;
        }

        private void showMyReservations()
        {
            clearPage();

            if (DBHelper.loggedinuserid <= 0 ||
                AuthHelper.loggedinroleid != AuthHelper.RoleCustomer)
            {
                MessageBox.Show(
                    "Deze pagina is alleen beschikbaar voor klanten.",
                    "Geen toegang",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            Panel pagePanel = createPagePanel();

            Button backButton = createButton(
                "? Terug naar auto's",
                new Size(170, 38),
                new Point(40, 30),
                Color.White,
                darkColor);

            backButton.Click += (sender, e) => showOverview();

            Label titleLabel = createLabel(
                "Mijn reserveringen",
                new Point(40, 85),
                new Font("Segoe UI", 24F, FontStyle.Bold),
                darkColor);

            DataGridView reservationsGrid = new DataGridView
            {
                Location = new Point(40, 145),
                Width = 900,
                Height = 350,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            DataTable reservations;

            try
            {
                reservations = DBHelper.getdataTable(
                    @"
                    SELECT
                        r.ID AS Reservering,
                        CONCAT(c.Brand, ' ', c.Model) AS Auto,
                        c.License_Plate AS Kenteken,
                        r.Date_Started AS Ophalen,
                        r.Date_Planned_Ending AS Terugbrengen,
                        r.Status AS Status,
                        r.Total_Price AS Totaalprijs
                    FROM rental AS r
                    INNER JOIN car AS c ON c.ID = r.CarID
                    WHERE r.UserID = @UserID
                    ORDER BY r.Date_Started DESC",
                    new Dictionary<string, object>
                    {
                        { "@UserID", DBHelper.loggedinuserid }
                    });

                reservationsGrid.DataSource = reservations;
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    "De reserveringen konden niet worden geladen.\n\n" +
                    exception.Message,
                    "Databasefout",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return;
            }

            Button detailsButton = createButton(
                "Bekijken",
                new Size(140, 42),
                new Point(40, 520),
                blueColor,
                Color.White);

            Button priceButton = createButton(
                "Prijsopbouw",
                new Size(140, 42),
                new Point(190, 520),
                Color.White,
                darkColor);

            Button editButton = createButton(
                "Wijzigen",
                new Size(140, 42),
                new Point(340, 520),
                Color.White,
                darkColor);

            Button cancelButton = createButton(
                "Annuleren",
                new Size(140, 42),
                new Point(490, 520),
                Color.FromArgb(220, 38, 38),
                Color.White);

            detailsButton.Click += (sender, e) =>
            {
                int? rentalId = getSelectedRentalId(reservationsGrid);

                if (rentalId.HasValue)
                {
                    showReservationDetails(rentalId.Value);
                }
            };

            priceButton.Click += (sender, e) =>
            {
                int? rentalId = getSelectedRentalId(reservationsGrid);

                if (rentalId.HasValue)
                {
                    showReservationPrice(rentalId.Value);
                }
            };

            editButton.Click += (sender, e) =>
            {
                int? rentalId = getSelectedRentalId(reservationsGrid);

                if (rentalId.HasValue)
                {
                    showEditReservationMessage(rentalId.Value);
                }
            };

            cancelButton.Click += (sender, e) =>
            {
                int? rentalId = getSelectedRentalId(reservationsGrid);

                if (rentalId.HasValue)
                {
                    //cancelReservation(rentalId.Value);
                }
            };

            pagePanel.Controls.Add(backButton);
            pagePanel.Controls.Add(titleLabel);
            pagePanel.Controls.Add(reservationsGrid);
            pagePanel.Controls.Add(detailsButton);
            pagePanel.Controls.Add(priceButton);
            pagePanel.Controls.Add(editButton);
            pagePanel.Controls.Add(cancelButton);

            Controls.Add(pagePanel);
        }

        private int? getSelectedRentalId(DataGridView reservationsGrid)
        {
            if (reservationsGrid.SelectedRows.Count == 0)
            {
                MessageBox.Show(
                    "Selecteer eerst een reservering.",
                    "Geen reservering geselecteerd",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return null;
            }

            return Convert.ToInt32(
                reservationsGrid.SelectedRows[0].Cells["Reservering"].Value);
        }

        private void showReservationDetails(int rentalId)
        {
            try
            {
                DataTable table = DBHelper.getdataTable(
                    @"
                    SELECT
                        r.ID,
                        r.Status,
                        r.Date_Started,
                        r.Date_Planned_Ending,
                        r.Price_Per_Day,
                        r.Total_Price,
                        c.Brand,
                        c.Model,
                        c.License_Plate
                    FROM rental AS r
                    INNER JOIN car AS c ON c.ID = r.CarID
                    WHERE r.ID = @RentalID
                      AND r.UserID = @UserID",
                    new Dictionary<string, object>
                    {
                        { "@RentalID", rentalId },
                        { "@UserID", DBHelper.loggedinuserid }
                    });

                if (table.Rows.Count == 0)
                {
                    MessageBox.Show(
                        "Deze reservering bestaat niet of hoort niet bij jouw account.",
                        "Geen toegang",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                DataRow row = table.Rows[0];

                MessageBox.Show(
                    "Reservering: " + row["ID"] + Environment.NewLine +
                    "Auto: " + row["Brand"] + " " + row["Model"] + Environment.NewLine +
                    "Kenteken: " + row["License_Plate"] + Environment.NewLine +
                    "Ophalen: " + row["Date_Started"] + Environment.NewLine +
                    "Terugbrengen: " + row["Date_Planned_Ending"] + Environment.NewLine +
                    "Status: " + row["Status"] + Environment.NewLine +
                    "Totaalprijs: " + formatPrice(Convert.ToDecimal(row["Total_Price"])),
                    "Reserveringsdetails",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    "De reservering kon niet worden geladen.\n\n" + exception.Message,
                    "Databasefout",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void showReservationPrice(int rentalId)
        {
            try
            {
                DataTable table = DBHelper.getdataTable(
                    @"
                    SELECT
                        r.Date_Started,
                        r.Date_Planned_Ending,
                        r.Price_Per_Day,
                        GREATEST(
                            1,
                            CEIL(
                                TIMESTAMPDIFF(
                                    MINUTE,
                                    r.Date_Started,
                                    r.Date_Planned_Ending
                                ) / 1440
                            )
                        ) AS Days,
                        GREATEST(
                            1,
                            CEIL(
                                TIMESTAMPDIFF(
                                    MINUTE,
                                    r.Date_Started,
                                    r.Date_Planned_Ending
                                ) / 1440
                            )
                        ) * r.Price_Per_Day AS Car_Total,
                        COALESCE(
                            (
                                SELECT SUM(ro.Option_Price)
                                FROM rental_option AS ro
                                WHERE ro.Rental_ID = r.ID
                            ),
                            0
                        ) AS Options_Total,
                        r.Total_Price AS Stored_Total
                    FROM rental AS r
                    WHERE r.ID = @RentalID
                      AND r.UserID = @UserID",
                    new Dictionary<string, object>
                    {
                        { "@RentalID", rentalId },
                        { "@UserID", DBHelper.loggedinuserid }
                    });

                if (table.Rows.Count == 0)
                {
                    MessageBox.Show(
                        "Deze reservering bestaat niet of hoort niet bij jouw account.",
                        "Geen toegang",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                DataRow row = table.Rows[0];

                decimal carTotal = Convert.ToDecimal(row["Car_Total"]);
                decimal optionsTotal = Convert.ToDecimal(row["Options_Total"]);
                decimal storedTotal = Convert.ToDecimal(row["Stored_Total"]);

                MessageBox.Show(
                    "Aantal dagen: " + row["Days"] + Environment.NewLine +
                    "Dagprijs: " + formatPrice(Convert.ToDecimal(row["Price_Per_Day"])) + Environment.NewLine +
                    "Subtotaal auto: " + formatPrice(carTotal) + Environment.NewLine +
                    "Extra opties: " + formatPrice(optionsTotal) + Environment.NewLine +
                    "Totaalprijs: " + formatPrice(carTotal + optionsTotal) + Environment.NewLine +
                    "Opgeslagen totaal: " + formatPrice(storedTotal),
                    "Prijsopbouw",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    "De prijs kon niet worden berekend.\n\n" + exception.Message,
                    "Databasefout",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void showEditReservationMessage(int rentalId)
        {
            MessageBox.Show(
                "Reservering #" + rentalId +
                " is geselecteerd om te wijzigen.",
                "Reservering wijzigen",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private Panel createHeader(string title, string subtitle)
        {
            Panel headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 115,
                BackColor = Color.Transparent
            };

            Label titleLabel = createLabel(
                title,
                new Point(0, 0),
                new Font("Segoe UI", 24F, FontStyle.Bold),
                darkColor);

            Label subtitleLabel = createLabel(
                subtitle,
                new Point(3, 48),
                new Font("Segoe UI", 11F),
                mutedColor);

            // Buttons live in a right-docked panel so they always stay visible,
            // whatever the window width. (Account is reached via the top-right menu.)
            Button messagesButton = createButton("Berichten", new Size(150, 40), new Point(10, 36), Color.White, darkColor);
            messagesButton.Click += (sender, e) => openMessages();

            Button reservationsButton = createButton("Mijn reserveringen", new Size(190, 40), new Point(180, 36), blueColor, Color.White);
            reservationsButton.Click += (sender, e) => showMyReservations();

            Panel navPanel = new Panel { Dock = DockStyle.Right, Width = 390, BackColor = Color.Transparent };
            navPanel.Controls.Add(messagesButton);
            navPanel.Controls.Add(reservationsButton);

            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(subtitleLabel);
            headerPanel.Controls.Add(navPanel);

            return headerPanel;
        }

        private void openAccount()
        {
            using (ProfileForm profileForm = new ProfileForm())
            {
                if (PopupForm.show(FindForm(), profileForm) == DialogResult.OK)
                {
                    Invalidate();
                }
            }
        }

        private void openMessages()
        {
            using (CustomerMessagesForm messagesForm = new CustomerMessagesForm())
            {
                PopupForm.show(FindForm(), messagesForm);
            }
        }

        private Panel createPagePanel()
        {
            return new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = backgroundColor,
                Padding = new Padding(40, 25, 40, 25)
            };
        }

        private Label createLabel(
            string text,
            Point location,
            Font font,
            Color color)
        {
            return new Label
            {
                AutoSize = true,
                Text = text,
                Location = location,
                Font = font,
                ForeColor = color,
                Cursor = Cursors.Hand
            };
        }

        private Button createButton(
            string text,
            Size size,
            Point location,
            Color backColor,
            Color foreColor)
        {
            Button button = new Button
            {
                Text = text,
                Size = size,
                Location = location,
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = foreColor,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            button.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            button.FlatAppearance.BorderSize = 1;

            if (backColor == blueColor)
            {
                button.FlatAppearance.BorderSize = 0;
            }

            return button;
        }

        private DateTimePicker createDatePicker(Point location, DateTime value)
        {
            DateTimePicker picker = new DateTimePicker
            {
                Location = location,
                Width = 260,
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd-MM-yyyy HH:mm",
                ShowUpDown = true,
                MinDate = DateTime.Now,
                Value = value
            };

            picker.ValueChanged += (sender, e) => updateTotalPrice();

            return picker;
        }

        private Label createMessageLabel(string text)
        {
            return new Label
            {
                AutoSize = true,
                Text = text,
                Font = new Font("Segoe UI", 12F),
                ForeColor = mutedColor,
                Margin = new Padding(5, 20, 0, 0)
            };
        }

        private string formatDate(object value)
        {
            DateTime date;

            if (value != null &&
                value != DBNull.Value &&
                DateTime.TryParse(Convert.ToString(value), out date))
            {
                return date.ToString("dd-MM-yyyy");
            }

            return "Onbekend";
        }

        private string formatPrice(decimal price)
        {
            return price.ToString(
                "C2",
                CultureInfo.GetCultureInfo("nl-NL"));
        }

        private void clearPage()
        {
            foreach (Control control in Controls.Cast<Control>().ToList())
            {
                control.Dispose();
            }

            Controls.Clear();
        }

        private sealed class CarInfo
        {
            public int Id { get; set; }

            public string LicensePlate { get; set; }

            public string Brand { get; set; }

            public string Model { get; set; }

            public string BuildDate { get; set; }

            public decimal DailyPrice { get; set; }

            public string Status { get; set; }

            public byte[] Photo { get; set; }
        }

        private sealed class ExtraOption
        {
            public int Id { get; set; }

            public string Name { get; set; }

            public string Description { get; set; }

            public decimal Price { get; set; }

            public override string ToString()
            {
                return Name + " - " + priceText();
            }

            private string priceText()
            {
                return Price.ToString(
                    "C2",
                    CultureInfo.GetCultureInfo("nl-NL"));
            }
        }

        private bool isCustomerReservation(int rentalId)
        {
            if (DBHelper.loggedinuserid <= 0 ||
                AuthHelper.loggedinroleid != AuthHelper.RoleCustomer)
            {
                return false;
            }

            object result = DBHelper.getScalar(
                @"
                SELECT COUNT(*)
                FROM rental
                WHERE ID = @RentalID
                  AND UserID = @UserID",
                new Dictionary<string, object>
                {
                    { "@RentalID", rentalId },
                    { "@UserID", DBHelper.loggedinuserid }
                });

            return Convert.ToInt32(result) == 1;
        }
    }
}
