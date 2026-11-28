using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AgLibrary.Logging;
using AgOpenGPS.Classes.Oeny;
using AgOpenGPS.Controls;
using AgOpenGPS.Core.Models;
using AgOpenGPS.Core.Translations;

namespace AgOpenGPS.Forms.Field
{
    // Lets the user search Hungarian OENY cadastral parcels (HRSZ) near the current position,
    // preview them on a pan/zoomable map, and pick one or more to use as the field boundary.
    public class FormOenyImport : Form
    {
        // Where the parcel outlines come from; the rest of the import flow is the same.
        public enum ParcelSource
        {
            Oeny,
            Geoshop
        }

        private class ParcelEntry
        {
            public string Hrsz;
            public string KshKod;
            public string TownName;
            public List<List<vec2>> LocalRings; // local plane easting/northing, ring 0 = outer boundary
            public double AreaHa;

            public string DisplayName => string.IsNullOrEmpty(TownName) ? Hrsz : $"{TownName} - {Hrsz}";
        }

        // Panel.DoubleBuffered is protected, so a tiny subclass is needed to stop the map from flickering on repaint.
        private class BufferedPanel : Panel
        {
            public BufferedPanel()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            }

            // WS_EX_COMPOSITED paints the child buttons (zoom / pan) in the same buffered pass as the map.
            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.ExStyle |= 0x02000000;
                    return cp;
                }
            }
        }

        private readonly FormGPS mf;
        private readonly ParcelSource _source;
        private readonly OenyClient _oenyClient = new OenyClient();
        private readonly GeoshopClient _geoshopClient = new GeoshopClient();
        private readonly EhtTransformationClient _ehtClient = new EhtTransformationClient();
        private readonly System.Threading.CancellationTokenSource _searchCts = new System.Threading.CancellationTokenSource();

        private List<ParcelEntry> _parcels = new List<ParcelEntry>();

        // Live drawing while the OENY walk runs: parcels waiting for coordinate conversion, the running
        // conversion, and a counter so results of an older search are dropped.
        private readonly List<OenyShapefileReader.RawParcel> _pendingPreview = new List<OenyShapefileReader.RawParcel>();
        private Task _livePreviewTask = Task.CompletedTask;
        private int _searchGeneration;
        // Once the user pans or zooms, the view is no longer auto-fitted to the growing parcel set.
        private bool _viewMovedByUser;

        // Orthophoto background: tiles by (level, col, row), the tiles already asked for, and the EOV -> local
        // plane affine map (origin + 2x2 matrix) used to place the EOV tiles on the map.
        private const float OrthoOpacity = 0.45f;
        private const int MaxOrthoTiles = 36;
        private const double OrthoAreaFactor = 1.25; // photo reaches a bit past the search area
        private readonly OenyOrthophotoClient _orthoClient = new OenyOrthophotoClient();
        private readonly Dictionary<(int, int, int), OenyOrthophotoClient.Tile> _orthoTiles = new Dictionary<(int, int, int), OenyOrthophotoClient.Tile>();
        private readonly HashSet<(int, int, int)> _orthoRequested = new HashSet<(int, int, int)>();
        private bool _hasEovToLocal;
        private double _eovOriginE, _eovOriginN;
        private vec2 _localOrigin;
        private double _eovToLocalEE, _eovToLocalNE, _eovToLocalEN, _eovToLocalNN;

        // View state for the preview panel (pan/zoom around the auto-fit view)
        private double _zoom = 1.0;
        private double _panEasting, _panNorthing;
        private double _fitScale = 1.0, _centerEasting, _centerNorthing;
        private bool _isDragging;
        private bool _didDrag;
        private Point _dragStartMouse;
        private double _dragStartPanEasting, _dragStartPanNorthing;

        // Vehicle position/heading snapshot taken when a search starts (the marker is static, no live updates).
        private bool _hasVehicleSnapshot;
        private vec2 _vehiclePos;
        private double _vehicleHeadingRad;

        // Touch-sized layout: top row and bottom buttons are twice the old 30/40 px height
        private const int TopRowTop = 10;
        private const int TopRowHeight = 60;
        private const int ContentTop = TopRowTop + TopRowHeight + 10;
        private const int BottomButtonHeight = 80;

        private NudlessNumericUpDown nudRadiusKm;
        private Button btnRadiusDown, btnRadiusUp;
        private Button btnSearch;
        private Button btnAddSelected;
        private Button btnCancel;
        private CheckedListBox clbParcels;
        private Panel pnlPreview;
        private Label lblStatus;
        private Button btnZoomIn, btnZoomOut;
        private Button btnPanUp, btnPanDown, btnPanLeft, btnPanRight;

        public FormOenyImport(Form callingForm, ParcelSource source = ParcelSource.Oeny)
        {
            mf = callingForm as FormGPS;
            _source = source;
            BuildUi();
        }

        private void BuildUi()
        {
            Text = _source == ParcelSource.Geoshop ? gStr.gsGeoshopImportTitle : gStr.gsOenyImportTitle;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(960, 680);
            MinimumSize = new Size(900, 520);

            // Top row is touch-sized: the stock NumericUpDown arrows can't be scaled, so the spinner is
            // hidden (tap the value for the keypad) and replaced by two big step buttons.
            var buttonFont = new Font("Tahoma", 14F, FontStyle.Bold);
            // 1.5x the default 8.25 pt for the label, status, result list and map arrows
            var textFont = new Font("Tahoma", 12F);

            var lblRadius = new Label { Text = gStr.gsOenySearchSize, Font = textFont, AutoSize = true };
            lblRadius.Left = 12;
            lblRadius.Top = TopRowTop + (TopRowHeight - lblRadius.PreferredHeight) / 2;

            btnRadiusDown = new Button { Text = "▼", Font = buttonFont, Width = TopRowHeight, Height = TopRowHeight, Top = TopRowTop };
            btnRadiusDown.Left = lblRadius.Left + lblRadius.PreferredWidth + 8;

            nudRadiusKm = new NudlessNumericUpDown
            {
                Font = new Font("Tahoma", 18F, FontStyle.Bold),
                Width = 90,
                Minimum = 0.1M,
                Maximum = _source == ParcelSource.Geoshop ? GeoshopClient.MaxSearchSizeKm : 10M,
                DecimalPlaces = 1,
                Increment = 0.1M,
                Value = 0.3M,
                TextAlign = HorizontalAlignment.Center
            };
            nudRadiusKm.Left = btnRadiusDown.Right + 4;
            nudRadiusKm.Top = TopRowTop + (TopRowHeight - nudRadiusKm.PreferredHeight) / 2;
            nudRadiusKm.Click += (s, e) => nudRadiusKm.ShowKeypad(this);

            btnRadiusUp = new Button { Text = "▲", Font = buttonFont, Width = TopRowHeight, Height = TopRowHeight, Top = TopRowTop };
            btnRadiusUp.Left = nudRadiusKm.Right + 4;

            btnRadiusDown.Click += (s, e) => nudRadiusKm.DownButton();
            btnRadiusUp.Click += (s, e) => nudRadiusKm.UpButton();

            btnSearch = new Button { Text = gStr.gsOenySearchHere, Font = buttonFont, Width = 260, Height = TopRowHeight, Top = TopRowTop };
            btnSearch.Left = btnRadiusUp.Right + 12;
            btnSearch.Click += async (s, e) => await SearchAsync();

            lblStatus = new Label { Font = textFont, AutoSize = false, AutoEllipsis = true, Text = string.Empty };
            lblStatus.Height = lblStatus.PreferredHeight;
            lblStatus.Left = btnSearch.Right + 12;
            lblStatus.Top = TopRowTop + (TopRowHeight - lblStatus.Height) / 2;

            clbParcels = new CheckedListBox
            {
                Left = 12,
                Top = ContentTop,
                Width = 390,
                Font = textFont,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,
                CheckOnClick = true,
                IntegralHeight = false
            };
            clbParcels.ItemCheck += (s, e) => BeginInvoke((Action)(() => pnlPreview.Invalidate()));

            pnlPreview = new BufferedPanel
            {
                Left = 12 + 390 + 12,
                Top = ContentTop,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            pnlPreview.Paint += PnlPreview_Paint;
            pnlPreview.MouseDown += PnlPreview_MouseDown;
            pnlPreview.MouseMove += PnlPreview_MouseMove;
            pnlPreview.MouseUp += PnlPreview_MouseUp;
            pnlPreview.MouseWheel += PnlPreview_MouseWheel;
            pnlPreview.Resize += (s, e) => pnlPreview.Invalidate();

            // Touch-friendly zoom buttons, top-right of the map
            btnZoomIn = new Button { Text = "+", Font = new Font("Tahoma", 20F, FontStyle.Bold), Width = 72, Height = 72, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnZoomOut = new Button { Text = "-", Font = new Font("Tahoma", 20F, FontStyle.Bold), Width = 72, Height = 72, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnZoomIn.Click += (s, e) => ZoomBy(1.25);
            btnZoomOut.Click += (s, e) => ZoomBy(0.8);

            // Touch-friendly pan (D-pad), top-left of the map
            btnPanUp = new Button { Font = textFont, Text = "\u25B2", Width = 60, Height = 60, Anchor = AnchorStyles.Top | AnchorStyles.Left };
            btnPanDown = new Button { Font = textFont, Text = "\u25BC", Width = 60, Height = 60, Anchor = AnchorStyles.Top | AnchorStyles.Left };
            btnPanLeft = new Button { Font = textFont, Text = "\u25C4", Width = 60, Height = 60, Anchor = AnchorStyles.Top | AnchorStyles.Left };
            btnPanRight = new Button { Font = textFont, Text = "\u25BA", Width = 60, Height = 60, Anchor = AnchorStyles.Top | AnchorStyles.Left };
            btnPanUp.Click += (s, e) => PanBy(0, 1);
            btnPanDown.Click += (s, e) => PanBy(0, -1);
            // Left/right are inverted relative to dx because the view center moves opposite the arrow's intent.
            btnPanLeft.Click += (s, e) => PanBy(1, 0);
            btnPanRight.Click += (s, e) => PanBy(-1, 0);

            pnlPreview.Controls.Add(btnZoomIn);
            pnlPreview.Controls.Add(btnZoomOut);
            pnlPreview.Controls.Add(btnPanUp);
            pnlPreview.Controls.Add(btnPanDown);
            pnlPreview.Controls.Add(btnPanLeft);
            pnlPreview.Controls.Add(btnPanRight);

            btnAddSelected = new Button
            {
                Text = gStr.gsOenyAddSelected,
                Font = buttonFont,
                Left = 12,
                Width = 400,
                Height = BottomButtonHeight,
                Enabled = false,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            btnAddSelected.Click += BtnAddSelected_Click;

            btnCancel = new Button
            {
                Text = gStr.gsCancel,
                Font = buttonFont,
                Width = 240,
                Height = BottomButtonHeight,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            btnCancel.Click += (s, e) => Close();

            Controls.Add(lblRadius);
            Controls.Add(btnRadiusDown);
            Controls.Add(nudRadiusKm);
            Controls.Add(btnRadiusUp);
            Controls.Add(btnSearch);
            Controls.Add(lblStatus);
            Controls.Add(clbParcels);
            Controls.Add(pnlPreview);
            Controls.Add(btnAddSelected);
            Controls.Add(btnCancel);

            LayoutFixedControls();
            Resize += (s, e) => LayoutFixedControls();
        }

        // Positions everything that depends on the current client size (bottom buttons, map overlay buttons).
        private void LayoutFixedControls()
        {
            lblStatus.Width = Math.Max(0, ClientSize.Width - lblStatus.Left - 12);

            int bottomButtonsTop = ClientSize.Height - BottomButtonHeight - 8;
            clbParcels.Height = bottomButtonsTop - 10 - clbParcels.Top;
            pnlPreview.Width = ClientSize.Width - pnlPreview.Left - 12;
            pnlPreview.Height = bottomButtonsTop - 10 - pnlPreview.Top;

            btnAddSelected.Top = bottomButtonsTop;
            btnCancel.Top = bottomButtonsTop;
            btnCancel.Left = ClientSize.Width - btnCancel.Width - 12;

            btnZoomIn.Left = pnlPreview.Width - btnZoomIn.Width - 10;
            btnZoomIn.Top = 10;
            btnZoomOut.Left = pnlPreview.Width - btnZoomOut.Width - 10;
            btnZoomOut.Top = btnZoomIn.Bottom + 6;

            btnPanUp.Left = 10 + btnPanLeft.Width;
            btnPanUp.Top = 10;
            btnPanLeft.Left = 10;
            btnPanLeft.Top = 10 + btnPanUp.Height;
            btnPanRight.Left = btnPanUp.Left + btnPanUp.Width;
            btnPanRight.Top = btnPanLeft.Top;
            btnPanDown.Left = btnPanUp.Left;
            btnPanDown.Top = btnPanLeft.Top + btnPanLeft.Height;
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await SearchAsync();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Stops a running OENY neighbour walk, which can take many requests.
            _searchCts.Cancel();
            base.OnFormClosing(e);
        }

        private async Task SearchAsync()
        {
            if (mf == null) return;

            // The search is centered on the current position, so the marker snapshot matches it.
            GeoCoord vehicleGeo = mf.AppModel.LocalPlane.ConvertWgs84ToGeoCoord(mf.AppModel.CurrentLatLon);
            _vehiclePos = new vec2(vehicleGeo.Easting, vehicleGeo.Northing);
            _vehicleHeadingRad = mf.AppModel.FixHeading.AngleInRadians;
            _hasVehicleSnapshot = true;

            btnSearch.Enabled = false;
            btnAddSelected.Enabled = false;
            lblStatus.Text = gStr.gsOenySearching;
            clbParcels.Items.Clear();
            _parcels = new List<ParcelEntry>();
            _searchGeneration++;
            _pendingPreview.Clear();
            _viewMovedByUser = false;
            pnlPreview.Invalidate();

            try
            {
                Task townsTask = KshLookupClient.EnsureLoadedAsync();

                Wgs84 center = mf.AppModel.CurrentLatLon;
                var (centerEasting, centerNorthing) = await _ehtClient.Wgs84ToEovAsync(center);

                double halfSizeM = (double)nudRadiusKm.Value * 1000.0 / 2.0;

                // Faded orthophoto background, loaded alongside the parcels (never blocks or fails the search).
                _ = LoadOrthophotoAsync(centerEasting, centerNorthing, halfSizeM);

                List<OenyShapefileReader.RawParcel> rawParcels;
                if (_source == ParcelSource.Geoshop)
                {
                    rawParcels = await _geoshopClient.GetParcelsAsync(
                        centerEasting - halfSizeM, centerNorthing - halfSizeM,
                        centerEasting + halfSizeM, centerNorthing + halfSizeM);
                }
                else
                {
                    // OENY can only answer "parcel at point": walk from the tractor's parcel to its
                    // neighbours while the probes stay within half the search size.
                    var progress = new Progress<(int Parcels, int WaitSeconds)>(p =>
                    {
                        if (IsDisposed) return;
                        lblStatus.Text = p.WaitSeconds > 0
                            ? $"{gStr.gsOenySearching} {p.Parcels} - {string.Format(gStr.gsOenyRateLimited, p.WaitSeconds)}"
                            : $"{gStr.gsOenySearching} {p.Parcels}";
                    });
                    // Each parcel is drawn as soon as it arrives; the final, sorted list replaces them at the end.
                    int generation = _searchGeneration;
                    rawParcels = await _oenyClient.GetParcelsAroundAsync(
                        centerEasting, centerNorthing, halfSizeM, progress, _searchCts.Token,
                        raw => QueueLivePreview(raw, generation));

                    // Let a running preview conversion finish so it cannot append after the final list.
                    try { await _livePreviewTask; } catch { /* preview only */ }
                }

                if (rawParcels.Count == 0)
                {
                    lblStatus.Text = gStr.gsOenyNoParcels;
                    return;
                }

                List<ParcelEntry> newParcels = await ConvertToEntriesAsync(rawParcels);
                await townsTask;
                foreach (var entry in newParcels)
                {
                    if (string.IsNullOrEmpty(entry.TownName)) entry.TownName = KshLookupClient.GetTownName(entry.KshKod);
                }

                // Keep the checks the user made on the live preview.
                var checkedKeys = new HashSet<string>(clbParcels.CheckedIndices.Cast<int>()
                    .Where(i => i < _parcels.Count).Select(i => _parcels[i].DisplayName));

                // Natural sort: town name, then HRSZ with numeric groups padded so "2" sorts before "10".
                _parcels = newParcels
                    .OrderBy(p => p.TownName ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(p => NaturalKey(p.Hrsz), StringComparer.Ordinal)
                    .ToList();

                clbParcels.Items.Clear();
                foreach (var parcel in _parcels)
                {
                    clbParcels.Items.Add($"{parcel.DisplayName}   ({parcel.AreaHa:0.00} ha)", checkedKeys.Contains(parcel.DisplayName));
                }

                if (!_viewMovedByUser) ResetView();

                lblStatus.Text = string.Format(gStr.gsOenyFoundParcels, _parcels.Count);
                btnAddSelected.Enabled = _parcels.Count > 0;
                pnlPreview.Invalidate();
            }
            catch (OperationCanceledException) when (_searchCts.IsCancellationRequested)
            {
                // Form closed during the search: nothing to show.
                return;
            }
            catch (Exception ex)
            {
                Log.EventWriter("OENY import error: " + ex);
                lblStatus.Text = gStr.gsError + ": " + ex.Message;
                FormDialog.Show(Text, string.Format(gStr.gsOenyFetchFailed, ex.Message), DialogSeverity.Error);
            }
            finally
            {
                if (!IsDisposed) btnSearch.Enabled = true;
            }
        }

        // Converts raw EOV parcels to local-plane entries; all ring points go to the EHT service in one bulk call.
        private async Task<List<ParcelEntry>> ConvertToEntriesAsync(List<OenyShapefileReader.RawParcel> rawParcels)
        {
            // Copy the points now: the rings may still be changed by the client after this method awaits.
            var allPoints = new List<(double Easting, double Northing)>();
            var ringPointCounts = new List<List<int>>();
            foreach (var raw in rawParcels)
            {
                var counts = new List<int>();
                foreach (var ring in raw.Rings)
                {
                    counts.Add(ring.Count);
                    allPoints.AddRange(ring);
                }
                ringPointCounts.Add(counts);
            }

            List<Wgs84> wgsPoints = await _ehtClient.EovToWgs84BulkAsync(allPoints);

            int cursor = 0;
            var entries = new List<ParcelEntry>(rawParcels.Count);
            for (int i = 0; i < rawParcels.Count; i++)
            {
                var localRings = new List<List<vec2>>();
                foreach (int count in ringPointCounts[i])
                {
                    var localRing = new List<vec2>(count);
                    for (int p = 0; p < count; p++)
                    {
                        GeoCoord geo = mf.AppModel.LocalPlane.ConvertWgs84ToGeoCoord(wgsPoints[cursor]);
                        localRing.Add(new vec2(geo.Easting, geo.Northing));
                        cursor++;
                    }
                    localRings.Add(localRing);
                }

                entries.Add(new ParcelEntry
                {
                    Hrsz = rawParcels[i].Hrsz,
                    KshKod = rawParcels[i].KshKod,
                    TownName = rawParcels[i].TownName,
                    LocalRings = localRings,
                    AreaHa = CalculatePolygonAreaHa(localRings.FirstOrDefault())
                });
            }
            return entries;
        }

        #region Orthophoto background

        // Downloads the orthophoto tiles around the search area (tiles already loaded are kept and reused).
        private async Task LoadOrthophotoAsync(double centerEasting, double centerNorthing, double halfSizeM)
        {
            try
            {
                if (!_hasEovToLocal) await BuildEovToLocalAsync(centerEasting, centerNorthing);
                if (IsDisposed) return;

                double half = halfSizeM * OrthoAreaFactor + 50;
                int level = OenyOrthophotoClient.PickLevel(2 * half, 2 * half, MaxOrthoTiles);
                var keys = OenyOrthophotoClient.TilesFor(level,
                        centerEasting - half, centerNorthing - half, centerEasting + half, centerNorthing + half)
                    .Where(k => _orthoRequested.Add(k))
                    .ToList();
                if (keys.Count == 0) return;

                await _orthoClient.DownloadTilesAsync(keys, OrthoOpacity, tile =>
                {
                    if (IsDisposed)
                    {
                        tile.Image.Dispose();
                        return;
                    }
                    _orthoTiles[(tile.Level, tile.Col, tile.Row)] = tile;
                    pnlPreview.Invalidate();
                }, _searchCts.Token);
            }
            catch (OperationCanceledException)
            {
                // Form closed.
            }
            catch (Exception ex)
            {
                Log.EventWriter("OENY orthophoto error: " + ex.Message);
            }
        }

        // The tiles are in EOV, the map in AgOpenGPS's local plane. Over a few km the relation is an affine map
        // (rotation by the meridian convergence + scale), measured here from three EOV points 1 km apart.
        private async Task BuildEovToLocalAsync(double centerEasting, double centerNorthing)
        {
            const double d = 1000.0;
            var eov = new List<(double Easting, double Northing)>
            {
                (centerEasting, centerNorthing),
                (centerEasting + d, centerNorthing),
                (centerEasting, centerNorthing + d)
            };
            List<Wgs84> wgs = await _ehtClient.EovToWgs84BulkAsync(eov);

            GeoCoord p0 = mf.AppModel.LocalPlane.ConvertWgs84ToGeoCoord(wgs[0]);
            GeoCoord pE = mf.AppModel.LocalPlane.ConvertWgs84ToGeoCoord(wgs[1]);
            GeoCoord pN = mf.AppModel.LocalPlane.ConvertWgs84ToGeoCoord(wgs[2]);

            _eovOriginE = centerEasting;
            _eovOriginN = centerNorthing;
            _localOrigin = new vec2(p0.Easting, p0.Northing);
            _eovToLocalEE = (pE.Easting - p0.Easting) / d;
            _eovToLocalNE = (pE.Northing - p0.Northing) / d;
            _eovToLocalEN = (pN.Easting - p0.Easting) / d;
            _eovToLocalNN = (pN.Northing - p0.Northing) / d;
            _hasEovToLocal = true;
        }

        private vec2 EovToLocal(double easting, double northing)
        {
            double dE = easting - _eovOriginE, dN = northing - _eovOriginN;
            return new vec2(
                _localOrigin.easting + _eovToLocalEE * dE + _eovToLocalEN * dN,
                _localOrigin.northing + _eovToLocalNE * dE + _eovToLocalNN * dN);
        }

        private void DrawOrthophoto(Graphics g)
        {
            if (!_hasEovToLocal || _orthoTiles.Count == 0) return;

            InterpolationMode oldInterpolation = g.InterpolationMode;
            PixelOffsetMode oldPixelOffset = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half; // avoids hairline seams between tiles

            var view = new RectangleF(0, 0, pnlPreview.ClientSize.Width, pnlPreview.ClientSize.Height);
            foreach (var tile in _orthoTiles.Values.OrderBy(t => t.Level))
            {
                PointF ul = ToScreen(EovToLocal(tile.MinEasting, tile.MaxNorthing));
                PointF ur = ToScreen(EovToLocal(tile.MinEasting + tile.SizeM, tile.MaxNorthing));
                PointF ll = ToScreen(EovToLocal(tile.MinEasting, tile.MaxNorthing - tile.SizeM));
                PointF lr = new PointF(ur.X + ll.X - ul.X, ur.Y + ll.Y - ul.Y);

                float minX = Math.Min(Math.Min(ul.X, ur.X), Math.Min(ll.X, lr.X));
                float maxX = Math.Max(Math.Max(ul.X, ur.X), Math.Max(ll.X, lr.X));
                float minY = Math.Min(Math.Min(ul.Y, ur.Y), Math.Min(ll.Y, lr.Y));
                float maxY = Math.Max(Math.Max(ul.Y, ur.Y), Math.Max(ll.Y, lr.Y));
                if (!view.IntersectsWith(RectangleF.FromLTRB(minX, minY, maxX, maxY))) continue;

                g.DrawImage(tile.Image, new[] { ul, ur, ll });
            }

            g.InterpolationMode = oldInterpolation;
            g.PixelOffsetMode = oldPixelOffset;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            foreach (var tile in _orthoTiles.Values) tile.Image?.Dispose();
            _orthoTiles.Clear();
            base.OnFormClosed(e);
        }

        #endregion

        // Called by the OENY client for every new parcel; batches them so the EHT service gets few, larger requests.
        private void QueueLivePreview(OenyShapefileReader.RawParcel raw, int generation)
        {
            if (generation != _searchGeneration) return;

            // Snapshot the rings: the client snaps shared corners in place at the end of the search.
            var copy = new OenyShapefileReader.RawParcel { Hrsz = raw.Hrsz, KshKod = raw.KshKod, TownName = raw.TownName };
            foreach (var ring in raw.Rings) copy.Rings.Add(new List<(double Easting, double Northing)>(ring));
            _pendingPreview.Add(copy);

            if (_livePreviewTask.IsCompleted)
                _livePreviewTask = RunLivePreviewAsync(generation);
        }

        private async Task RunLivePreviewAsync(int generation)
        {
            try
            {
                while (_pendingPreview.Count > 0)
                {
                    var batch = new List<OenyShapefileReader.RawParcel>(_pendingPreview);
                    _pendingPreview.Clear();

                    List<ParcelEntry> entries = await ConvertToEntriesAsync(batch);
                    if (IsDisposed || generation != _searchGeneration) return;

                    foreach (var entry in entries)
                    {
                        _parcels.Add(entry);
                        clbParcels.Items.Add($"{entry.DisplayName}   ({entry.AreaHa:0.00} ha)");
                    }

                    if (!_viewMovedByUser) ResetView();
                    pnlPreview.Invalidate();
                }
            }
            catch (Exception ex)
            {
                // The live view is only a preview; the final conversion at the end of the search reports real errors.
                Log.EventWriter("OENY live preview error: " + ex.Message);
            }
        }

        private static string NaturalKey(string s)
        {
            return System.Text.RegularExpressions.Regex.Replace(s ?? string.Empty, "\\d+", m => m.Value.PadLeft(10, '0'));
        }

        private static double CalculatePolygonAreaHa(List<vec2> ring)
        {
            if (ring == null || ring.Count < 3) return 0;

            double area = 0;
            int j = ring.Count - 1;
            for (int i = 0; i < ring.Count; j = i++)
            {
                area += (ring[j].easting + ring[i].easting) * (ring[j].northing - ring[i].northing);
            }
            return Math.Abs(area / 2.0) * 0.0001;
        }

        #region Pan / zoom / hit-test

        // Recomputes the auto-fit scale/center for the current parcel set and resets pan/zoom.
        private void ResetView()
        {
            _zoom = 1.0;
            _panEasting = 0;
            _panNorthing = 0;

            if (_parcels.Count == 0) return;

            double minE = double.MaxValue, maxE = double.MinValue, minN = double.MaxValue, maxN = double.MinValue;
            foreach (var parcel in _parcels)
            {
                foreach (var ring in parcel.LocalRings)
                {
                    foreach (var pt in ring)
                    {
                        if (pt.easting < minE) minE = pt.easting;
                        if (pt.easting > maxE) maxE = pt.easting;
                        if (pt.northing < minN) minN = pt.northing;
                        if (pt.northing > maxN) maxN = pt.northing;
                    }
                }
            }

            _centerEasting = (minE + maxE) / 2.0;
            _centerNorthing = (minN + maxN) / 2.0;

            double spanE = Math.Max(1, maxE - minE);
            double spanN = Math.Max(1, maxN - minN);
            const double margin = 30;
            _fitScale = Math.Min((pnlPreview.Width - 2 * margin) / spanE, (pnlPreview.Height - 2 * margin) / spanN);
            if (_fitScale <= 0 || double.IsInfinity(_fitScale)) _fitScale = 1.0;
        }

        private double CurrentScale => _fitScale * _zoom;

        private PointF ToScreen(vec2 pt)
        {
            double scale = CurrentScale;
            double worldE = pt.easting - _centerEasting - _panEasting;
            double worldN = pt.northing - _centerNorthing - _panNorthing;
            float x = (float)(pnlPreview.Width / 2.0 + worldE * scale);
            float y = (float)(pnlPreview.Height / 2.0 - worldN * scale); // flip so north is up
            return new PointF(x, y);
        }

        private vec2 ToWorld(Point screenPt)
        {
            double scale = CurrentScale;
            double worldE = (screenPt.X - pnlPreview.Width / 2.0) / scale + _centerEasting + _panEasting;
            double worldN = -(screenPt.Y - pnlPreview.Height / 2.0) / scale + _centerNorthing + _panNorthing;
            return new vec2(worldE, worldN);
        }

        private void ZoomBy(double factor)
        {
            _zoom = Math.Max(0.2, Math.Min(30.0, _zoom * factor));
            _viewMovedByUser = true;
            pnlPreview.Invalidate();
        }

        // dx/dy are in "screen-fraction" units: -1/0/1 for D-pad taps, or pixels/scale for dragging.
        private void PanBy(double dx, double dy)
        {
            double stepWorld = (pnlPreview.Width / CurrentScale) * 0.2;
            _panEasting -= dx * stepWorld;
            _panNorthing += dy * stepWorld;
            _viewMovedByUser = true;
            pnlPreview.Invalidate();
        }

        private void PnlPreview_MouseWheel(object sender, MouseEventArgs e)
        {
            ZoomBy(e.Delta > 0 ? 1.15 : 1.0 / 1.15);
        }

        private void PnlPreview_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            _isDragging = true;
            _didDrag = false;
            _dragStartMouse = e.Location;
            _dragStartPanEasting = _panEasting;
            _dragStartPanNorthing = _panNorthing;
        }

        private void PnlPreview_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;

            int dxPixels = e.Location.X - _dragStartMouse.X;
            int dyPixels = e.Location.Y - _dragStartMouse.Y;

            if (!_didDrag && (Math.Abs(dxPixels) > 4 || Math.Abs(dyPixels) > 4))
            {
                _didDrag = true;
                _viewMovedByUser = true;
            }

            if (!_didDrag) return;

            double scale = CurrentScale;
            _panEasting = _dragStartPanEasting - dxPixels / scale;
            _panNorthing = _dragStartPanNorthing + dyPixels / scale;
            pnlPreview.Invalidate();
        }

        private void PnlPreview_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            bool wasDrag = _didDrag;
            _isDragging = false;
            _didDrag = false;

            if (wasDrag || _parcels.Count == 0) return;

            // Treat as a tap/click: toggle whichever parcel is under the cursor.
            vec2 worldPt = ToWorld(e.Location);
            for (int i = _parcels.Count - 1; i >= 0; i--)
            {
                var outer = _parcels[i].LocalRings.FirstOrDefault();
                if (outer != null && PointInPolygon(worldPt, outer))
                {
                    clbParcels.SetItemChecked(i, !clbParcels.GetItemChecked(i));
                    break;
                }
            }
        }

        private static bool PointInPolygon(vec2 pt, List<vec2> ring)
        {
            bool inside = false;
            int j = ring.Count - 1;
            for (int i = 0; i < ring.Count; j = i++)
            {
                if (((ring[i].northing > pt.northing) != (ring[j].northing > pt.northing)) &&
                    (pt.easting < (ring[j].easting - ring[i].easting) * (pt.northing - ring[i].northing) / (ring[j].northing - ring[i].northing) + ring[i].easting))
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        #endregion

        private void PnlPreview_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            DrawOrthophoto(g);

            for (int i = 0; i < _parcels.Count; i++)
            {
                bool isChecked = i < clbParcels.Items.Count && clbParcels.GetItemChecked(i);
                Color color = isChecked ? Color.OrangeRed : Color.SteelBlue;

                using (var pen = new Pen(color, isChecked ? 2.5f : 1.5f))
                using (var brush = new SolidBrush(Color.FromArgb(isChecked ? 90 : 40, color)))
                {
                    foreach (var ring in _parcels[i].LocalRings)
                    {
                        if (ring.Count < 3) continue;
                        PointF[] points = ring.Select(ToScreen).ToArray();
                        g.FillPolygon(brush, points);
                        g.DrawPolygon(pen, points);
                    }
                }
            }

            DrawExistingField(g);
            DrawVehicleMarker(g);
            DrawSelectionTotal(g);
        }

        // Overlays the field's current boundaries and visible tracks, so the parcels can be compared against them.
        private void DrawExistingField(Graphics g)
        {
            if (mf == null) return;

            using (var bndPen = new Pen(Color.DarkGreen, 2.5f) { DashStyle = DashStyle.Dash })
            {
                foreach (var bnd in mf.bnd.bndList)
                {
                    if (bnd.fenceLine.Count < 3) continue;
                    PointF[] points = bnd.fenceLine.Select(p => ToScreen(new vec2(p.easting, p.northing))).ToArray();
                    g.DrawPolygon(bndPen, points);
                }
            }

            using (var trkPen = new Pen(Color.Magenta, 2f))
            {
                foreach (var trk in mf.trk.gArr)
                {
                    if (!trk.isVisible) continue;

                    if (trk.mode == TrackMode.AB)
                    {
                        // AB lines are infinite in the field; extend them well past A and B like the main view does.
                        const double extend = 2000;
                        var a = new vec2(trk.ptA.easting - Math.Sin(trk.heading) * extend, trk.ptA.northing - Math.Cos(trk.heading) * extend);
                        var b = new vec2(trk.ptB.easting + Math.Sin(trk.heading) * extend, trk.ptB.northing + Math.Cos(trk.heading) * extend);
                        g.DrawLine(trkPen, ToScreen(a), ToScreen(b));
                    }
                    else if (trk.curvePts != null && trk.curvePts.Count >= 2)
                    {
                        PointF[] points = trk.curvePts.Select(p => ToScreen(new vec2(p.easting, p.northing))).ToArray();
                        g.DrawLines(trkPen, points);
                    }
                }
            }
        }

        // Bottom-left box with the number and total area of the checked parcels.
        private void DrawSelectionTotal(Graphics g)
        {
            int count = 0;
            double totalHa = 0;
            for (int i = 0; i < _parcels.Count && i < clbParcels.Items.Count; i++)
            {
                if (!clbParcels.GetItemChecked(i)) continue;
                count++;
                totalHa += _parcels[i].AreaHa;
            }

            if (count == 0) return;

            string text = $"{gStr.gsSelected}: {count}   {gStr.gsTotal}: {totalHa:0.00} ha";
            using (var font = new Font("Tahoma", 14F, FontStyle.Bold))
            {
                SizeF size = g.MeasureString(text, font);
                var box = new RectangleF(10, pnlPreview.ClientSize.Height - size.Height - 18, size.Width + 16, size.Height + 8);
                using (var bg = new SolidBrush(Color.FromArgb(220, Color.White)))
                using (var border = new Pen(Color.OrangeRed, 2f))
                {
                    g.FillRectangle(bg, box);
                    g.DrawRectangle(border, box.X, box.Y, box.Width, box.Height);
                }
                g.DrawString(text, font, Brushes.Black, box.X + 8, box.Y + 4);
            }
        }

        // Draws the tractor's position + heading (as of the search) as a yellow arrow on top of the parcels.
        private void DrawVehicleMarker(Graphics g)
        {
            if (!_hasVehicleSnapshot) return;

            PointF center = ToScreen(_vehiclePos);
            double headingRad = _vehicleHeadingRad;

            const float size = 12f;
            PointF tip = new PointF(
                center.X + (float)(Math.Sin(headingRad) * size * 1.6),
                center.Y - (float)(Math.Cos(headingRad) * size * 1.6));
            PointF left = new PointF(
                center.X + (float)(Math.Sin(headingRad + 2.5) * size),
                center.Y - (float)(Math.Cos(headingRad + 2.5) * size));
            PointF right = new PointF(
                center.X + (float)(Math.Sin(headingRad - 2.5) * size),
                center.Y - (float)(Math.Cos(headingRad - 2.5) * size));

            using (var brush = new SolidBrush(Color.Gold))
            using (var pen = new Pen(Color.Black, 1.5f))
            {
                PointF[] arrow = { tip, left, right };
                g.FillPolygon(brush, arrow);
                g.DrawPolygon(pen, arrow);
            }
        }

        private void BtnAddSelected_Click(object sender, EventArgs e)
        {
            if (mf == null) return;

            List<int> selectedIndices = clbParcels.CheckedIndices.Cast<int>().ToList();
            if (selectedIndices.Count == 0)
            {
                FormDialog.Show(gStr.gsOenyImport, gStr.gsOenySelectParcel, DialogSeverity.Error);
                return;
            }

            if (mf.bnd.bndList.Count > 0)
            {
                DialogResult result = FormDialog.ShowQuestion(gStr.gsOenyBoundaryExists, gStr.gsOenyReplaceBoundary);
                if (result == DialogResult.OK)
                {
                    mf.bnd.bndList.Clear();
                }
                // Cancel: keep the existing outer boundary and add the new parcel(s) as extra inner boundary/boundaries.
            }

            var selectedRings = selectedIndices
                .Select(index => _parcels[index].LocalRings.FirstOrDefault())
                .Where(ring => ring != null && ring.Count >= 3)
                .ToList();

            // Adjacent parcels sharing an exact border get merged into one outline instead of overlapping boundaries.
            List<List<vec2>> mergedRings = PolygonUnion.Union(selectedRings);

            foreach (var ring in mergedRings)
            {
                var boundary = new CBoundaryList();
                foreach (vec2 pt in ring)
                {
                    boundary.fenceLine.Add(new vec3(pt.easting, pt.northing, 0));
                }

                boundary.CalculateFenceArea(mf.bnd.bndList.Count);
                boundary.FixFenceLine(mf.bnd.bndList.Count);
                mf.bnd.bndList.Add(boundary);
            }

            mf.fd.UpdateFieldBoundaryGUIAreas();
            mf.CalculateMinMax();
            mf.FileSaveBoundary();
            mf.bnd.BuildTurnLines();
            mf.btnABDraw.Visible = true;

            Log.EventWriter($"{_source} Import: added {selectedIndices.Count} parcel(s), merged into {mergedRings.Count} boundary/boundaries");

            Close();
        }
    }
}
