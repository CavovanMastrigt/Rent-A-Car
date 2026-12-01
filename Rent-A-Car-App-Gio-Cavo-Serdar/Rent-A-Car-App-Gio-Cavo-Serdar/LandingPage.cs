using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace Rent_A_Car_App_Gio_Cavo_Serdar
{
    // Publieke homepage die getoond wordt zolang niemand is ingelogd.
    // Een echte website-achtige pagina: hero, voordelen, ons wagenpark
    // (met live auto's en prijzen uit de database) en de openingstijden.
    public class LandingPage : UserControl
    {
        // Opgeroepen wanneer de bezoeker wil inloggen of registreren; HomeForm
        // opent daarop het bijbehorende popup-scherm.
        public event EventHandler LoginRequested;
        public event EventHandler RegisterRequested;

        private static readonly Color Dark = Color.FromArgb(17, 24, 39);
        private static readonly Color Ink = Color.FromArgb(17, 24, 39);
        private static readonly Color Muted = Color.FromArgb(107, 114, 128);
        private static readonly Color Accent = Color.FromArgb(37, 99, 235);
        private static readonly Color AccentHover = Color.FromArgb(29, 78, 216);
        private static readonly Color Border = Color.FromArgb(229, 231, 235);
        private static readonly Color LightBg = Color.FromArgb(243, 244, 246);
        private static readonly Color OnDarkSoft = Color.FromArgb(209, 213, 219);
        private static readonly Color OnDarkAccent = Color.FromArgb(147, 197, 253);
        private static readonly CultureInfo Dutch = new CultureInfo("nl-NL");

        private Panel scroll;
        private readonly List<Panel> inners = new List<Panel>();
        private Panel[] featureCols = new Panel[3];
        private FlowLayoutPanel fleetFlow;
        private Panel fleetOuter;
        private Panel fleetInner;
        private Panel hoursCard;

        public LandingPage()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            buildUi();
        }

        private void buildUi()
        {
            scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            Controls.Add(scroll);

            Panel hero = buildHero();
            Panel features = buildFeatures();
            Panel fleet = buildFleet();
            Panel hours = buildHours();
            Panel footer = buildFooter();

            // In omgekeerde volgorde toevoegen: bij Dock = Top staat het laatst
            // toegevoegde paneel bovenaan.
            foreach (Panel section in new[] { footer, hours, fleet, features, hero })
            {
                section.Dock = DockStyle.Top;
                scroll.Controls.Add(section);
            }

            scroll.Resize += (s, e) => layout();
            layout();
        }

        // Houdt de gecentreerde contentkolom en de responsieve onderdelen op maat.
        private void layout()
        {
            int sw = scroll.ClientSize.Width;
            int innerW = Math.Min(1100, Math.Max(560, sw - 80));
            if (innerW > sw - 32)
            {
                innerW = Math.Max(320, sw - 32);
            }
            int left = Math.Max(16, (sw - innerW) / 2);

            foreach (Panel inner in inners)
            {
                inner.Left = left;
                inner.Width = innerW;
            }

            if (featureCols[0] != null)
            {
                int gap = 24;
                int colW = (innerW - 2 * gap) / 3;
                for (int i = 0; i < 3; i++)
                {
                    featureCols[i].Left = i * (colW + gap);
                    featureCols[i].Width = colW;
                }
            }

            if (fleetFlow != null && fleetOuter != null)
            {
                fleetFlow.Width = innerW;

                // Laat het wagenpark-vak meegroeien met het aantal rijen kaarten,
                // zodat je via de pagina naar elke zichtbare auto kunt scrollen in
                // plaats van dat de onderste rij wordt afgekapt.
                int flowTop = fleetFlow.Top;
                int flowHeight = fleetFlow.GetPreferredSize(new Size(innerW, 0)).Height;
                fleetFlow.Height = flowHeight;

                int sectionHeight = flowTop + flowHeight + 48;
                fleetInner.Height = sectionHeight;
                fleetOuter.Height = sectionHeight;
            }

            if (hoursCard != null)
            {
                hoursCard.Left = Math.Max(0, (innerW - hoursCard.Width) / 2);
            }
        }

        // Maakt het binnenpaneel (gecentreerde contentkolom) voor een sectie.
        private Panel makeInner(Panel outer, int height)
        {
            var inner = new Panel
            {
                Top = 0,
                Width = 1040,
                Height = height,
                BackColor = Color.Transparent
            };
            outer.Controls.Add(inner);
            inners.Add(inner);
            return inner;
        }

        private Panel buildHero()
        {
            var outer = new Panel { Height = 400, BackColor = Dark };
            Panel inner = makeInner(outer, 400);

            inner.Controls.Add(new Label
            {
                Text = "RENT A CAR",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = OnDarkAccent,
                AutoSize = true,
                Location = new Point(2, 86)
            });

            inner.Controls.Add(new Label
            {
                Text = "Huur eenvoudig de\nperfecte auto.",
                Font = new Font("Segoe UI", 38F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(760, 130),
                Location = new Point(0, 116)
            });

            inner.Controls.Add(new Label
            {
                Text = "Van stadsauto tot ruime gezinswagen — online geregeld in een paar klikken.",
                Font = new Font("Segoe UI", 13F),
                ForeColor = OnDarkSoft,
                AutoSize = false,
                Size = new Size(640, 28),
                Location = new Point(2, 256)
            });

            var btnLogin = new Button
            {
                Text = "Inloggen",
                Size = new Size(180, 50),
                Location = new Point(2, 306),
                FlatStyle = FlatStyle.Flat,
                BackColor = Accent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.FlatAppearance.MouseOverBackColor = AccentHover;
            btnLogin.Click += (s, e) => LoginRequested?.Invoke(this, EventArgs.Empty);

            var btnRegister = new Button
            {
                Text = "Account aanmaken",
                Size = new Size(200, 50),
                Location = new Point(196, 306),
                FlatStyle = FlatStyle.Flat,
                BackColor = Dark,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnRegister.FlatAppearance.BorderColor = Color.FromArgb(75, 85, 99);
            btnRegister.FlatAppearance.BorderSize = 1;
            btnRegister.Click += (s, e) => RegisterRequested?.Invoke(this, EventArgs.Empty);

            inner.Controls.Add(btnLogin);
            inner.Controls.Add(btnRegister);
            return outer;
        }

        private Panel buildFeatures()
        {
            var outer = new Panel { Height = 210, BackColor = Color.White };
            Panel inner = makeInner(outer, 210);

            featureCols[0] = makeFeature("🚗", "Ruime keuze",
                "Tientallen auto's voor elke rit en elk budget.");
            featureCols[1] = makeFeature("💶", "Scherpe prijzen",
                "Heldere dagprijzen, zonder verrassingen achteraf.");
            featureCols[2] = makeFeature("⚡", "Snel geregeld",
                "Reserveer online en rij vaak dezelfde dag nog weg.");

            foreach (Panel col in featureCols)
            {
                col.Top = 46;
                inner.Controls.Add(col);
            }
            return outer;
        }

        private Panel makeFeature(string icon, string title, string desc)
        {
            var col = new Panel { Height = 120, BackColor = Color.Transparent };
            col.Controls.Add(new Label
            {
                Text = icon,
                Font = new Font("Segoe UI Emoji", 24F),
                AutoSize = true,
                Location = new Point(0, 0)
            });
            col.Controls.Add(new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Ink,
                AutoSize = true,
                Location = new Point(2, 48)
            });
            col.Controls.Add(new Label
            {
                Text = desc,
                Font = new Font("Segoe UI", 10F),
                ForeColor = Muted,
                AutoSize = false,
                Size = new Size(320, 44),
                Location = new Point(2, 76)
            });
            return col;
        }

        private Panel buildFleet()
        {
            var outer = new Panel { Height = 720, BackColor = LightBg };
            Panel inner = makeInner(outer, 720);
            fleetOuter = outer;
            fleetInner = inner;

            inner.Controls.Add(new Label
            {
                Text = "Ons wagenpark",
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Ink,
                AutoSize = true,
                Location = new Point(0, 44)
            });
            inner.Controls.Add(new Label
            {
                Text = "Een greep uit onze beschikbare auto's.",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(2, 88)
            });

            fleetFlow = new FlowLayoutPanel
            {
                Location = new Point(0, 128),
                Width = 1040,
                Height = 560,
                WrapContents = true,
                AutoScroll = false,
                BackColor = Color.Transparent
            };

            List<FeaturedCar> cars = loadFeaturedCars();
            if (cars.Count == 0)
            {
                fleetFlow.Controls.Add(new Label
                {
                    Text = "Op dit moment zijn er geen auto's om te tonen.",
                    Font = new Font("Segoe UI", 11F),
                    ForeColor = Muted,
                    AutoSize = true,
                    Margin = new Padding(2, 8, 0, 0)
                });
            }
            else
            {
                for (int i = 0; i < cars.Count; i++)
                {
                    fleetFlow.Controls.Add(createCarCard(cars[i], i));
                }
            }

            inner.Controls.Add(fleetFlow);
            return outer;
        }

        // Een auto zoals getoond in het wagenpark-overzicht.
        private sealed class FeaturedCar
        {
            public string Brand;
            public string Model;
            public string Price;
            public byte[] Photo;
        }

        // Terugval-afbeeldingen voor auto's die (nog) geen foto in de database hebben.
        private static readonly string CatFolder =
            @"C:\Users\giova\OneDrive - ROC van Twente\Bureaublad\silly cat";
        private List<string> catFiles;

        // Haalt een paar beschikbare auto's op uit de database.
        private List<FeaturedCar> loadFeaturedCars()
        {
            var result = new List<FeaturedCar>();
            try
            {
                DataTable table = DBHelper.getdataTable(@"
                    SELECT Brand, Model, Daily_Price, Photo
                    FROM car
                    WHERE LOWER(Car_Status) = 'active'
                    ORDER BY ID
                    LIMIT 6");

                foreach (DataRow row in table.Rows)
                {
                    decimal price = Convert.ToDecimal(row["Daily_Price"]);
                    result.Add(new FeaturedCar
                    {
                        Brand = Convert.ToString(row["Brand"]),
                        Model = Convert.ToString(row["Model"]),
                        Price = price.ToString("C2", Dutch) + " per dag",
                        Photo = row["Photo"] == DBNull.Value ? null : row["Photo"] as byte[]
                    });
                }
            }
            catch (Exception)
            {
                // Zonder database laten we het wagenpark gewoon leeg.
            }
            return result;
        }

        // De beschikbare terugval-afbeeldingen (silly cat), één keer ingelezen.
        private List<string> CatFiles()
        {
            if (catFiles == null)
            {
                catFiles = new List<string>();
                try
                {
                    if (Directory.Exists(CatFolder))
                    {
                        foreach (string file in Directory.GetFiles(CatFolder))
                        {
                            string ext = Path.GetExtension(file).ToLowerInvariant();
                            if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" ||
                                ext == ".gif" || ext == ".bmp")
                            {
                                catFiles.Add(file);
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // Geen terugval-map beschikbaar.
                }
            }
            return catFiles;
        }

        // Geeft de foto van een auto, anders een terugval-afbeelding, anders null.
        private Image loadCarImage(byte[] photo, int index)
        {
            if (photo != null && photo.Length > 0)
            {
                try
                {
                    using (var ms = new MemoryStream(photo))
                    using (var img = Image.FromStream(ms))
                    {
                        return new Bitmap(img);
                    }
                }
                catch (Exception)
                {
                    // Val terug op een afbeelding uit de map.
                }
            }

            List<string> cats = CatFiles();
            if (cats.Count > 0)
            {
                try
                {
                    using (var img = Image.FromFile(cats[index % cats.Count]))
                    {
                        return new Bitmap(img);
                    }
                }
                catch (Exception)
                {
                    // Niets te tonen.
                }
            }
            return null;
        }

        private Panel createCarCard(FeaturedCar car, int index)
        {
            var card = new Panel
            {
                Width = 240,
                Height = 250,
                Margin = new Padding(0, 0, 20, 20),
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };
            card.Paint += (s, e) =>
            {
                using (var pen = new Pen(Border))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            var image = new PictureBox
            {
                Location = new Point(1, 1),
                Size = new Size(238, 130),
                BackColor = Dark,
                SizeMode = PictureBoxSizeMode.Zoom,
                Cursor = Cursors.Hand
            };
            Image photo = loadCarImage(car.Photo, index);
            if (photo != null)
            {
                image.Image = photo;
            }
            else
            {
                image.Controls.Add(new Label
                {
                    Dock = DockStyle.Fill,
                    Text = "🚗",
                    Font = new Font("Segoe UI Emoji", 30F),
                    ForeColor = Color.FromArgb(75, 85, 99),
                    TextAlign = ContentAlignment.MiddleCenter
                });
            }

            var lblBrand = new Label
            {
                Text = car.Brand,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(14, 144)
            };
            var lblModel = new Label
            {
                Text = car.Model,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Ink,
                AutoSize = true,
                Location = new Point(13, 164)
            };
            var lblPrice = new Label
            {
                Text = car.Price,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Accent,
                AutoSize = true,
                Location = new Point(14, 200)
            };
            var lblCta = new Label
            {
                Text = "Reserveer →",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(150, 202)
            };

            card.Controls.Add(image);
            card.Controls.Add(lblBrand);
            card.Controls.Add(lblModel);
            card.Controls.Add(lblPrice);
            card.Controls.Add(lblCta);

            // Overal op de kaart klikken opent het inlogscherm (reserveren kan na login).
            EventHandler click = (s, e) => LoginRequested?.Invoke(this, EventArgs.Empty);
            card.Click += click;
            foreach (Control child in card.Controls)
            {
                child.Click += click;
                if (child == image)
                {
                    foreach (Control grand in child.Controls)
                    {
                        grand.Click += click;
                    }
                }
            }
            return card;
        }

        private Panel buildHours()
        {
            var outer = new Panel { Height = 460, BackColor = Color.White };
            Panel inner = makeInner(outer, 460);

            inner.Controls.Add(new Label
            {
                Text = "Openingstijden",
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Ink,
                AutoSize = false,
                Size = new Size(1040, 36),
                Location = new Point(0, 40),
                TextAlign = ContentAlignment.MiddleCenter
            });
            inner.Controls.Add(new Label
            {
                Text = "Kom langs tijdens onze openingsuren om je auto op te halen of terug te brengen.",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Muted,
                AutoSize = false,
                Size = new Size(1040, 24),
                Location = new Point(0, 82),
                TextAlign = ContentAlignment.MiddleCenter
            });

            hoursCard = new Panel
            {
                Width = 460,
                Height = 300,
                Location = new Point(0, 128),
                BackColor = Color.White
            };
            hoursCard.Paint += (s, e) =>
            {
                using (var pen = new Pen(Border))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, hoursCard.Width - 1, hoursCard.Height - 1);
                }
            };

            OpeningHours.Load();

            string[] dayNames = { "Maandag", "Dinsdag", "Woensdag", "Donderdag", "Vrijdag", "Zaterdag", "Zondag" };
            DayOfWeek[] days =
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
            };

            int y = 20;
            for (int i = 0; i < 7; i++)
            {
                string value = OpeningHours.DisplayFor(days[i]) ?? "Nog niet bekend";
                bool closed = value == "Gesloten";

                hoursCard.Controls.Add(new Label
                {
                    Text = dayNames[i],
                    Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                    ForeColor = Ink,
                    AutoSize = true,
                    Location = new Point(28, y)
                });
                hoursCard.Controls.Add(new Label
                {
                    Text = value,
                    Font = new Font("Segoe UI", 10.5F),
                    ForeColor = closed ? Color.FromArgb(220, 38, 38) : Color.FromArgb(55, 65, 81),
                    AutoSize = false,
                    Size = new Size(170, 20),
                    Location = new Point(262, y),
                    TextAlign = ContentAlignment.MiddleRight
                });

                if (i < 6)
                {
                    hoursCard.Controls.Add(new Panel
                    {
                        Location = new Point(28, y + 28),
                        Size = new Size(404, 1),
                        BackColor = Color.FromArgb(243, 244, 246)
                    });
                }
                y += 39;
            }

            inner.Controls.Add(hoursCard);
            return outer;
        }

        private Panel buildFooter()
        {
            var outer = new Panel { Height = 120, BackColor = Dark };
            Panel inner = makeInner(outer, 120);

            inner.Controls.Add(new Label
            {
                Text = "Rent A Car",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(2, 32)
            });
            inner.Controls.Add(new Label
            {
                Text = "Autoweg 1, 1000 AA Amsterdam    •    020 123 4567    •    info@rentacar.nl",
                Font = new Font("Segoe UI", 10F),
                ForeColor = OnDarkSoft,
                AutoSize = true,
                Location = new Point(2, 62)
            });
            return outer;
        }
    }
}
