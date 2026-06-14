using System;
    using System.Collections.ObjectModel;
    using System.Collections.Specialized;
    using System.ComponentModel;
    using System.Globalization;
    using Avalonia.Threading;
    using CommunityToolkit.Mvvm.Input;
    using Stretcher.Models;
    using StretcherUI.Models;

    namespace StretcherUI.ViewModels;

    /// <summary>
    ///     Provides state for the stretcher visualization: motor and membrane positions,
    ///     stretch percentage and millimeter readouts, and all geometry calculations for rendering the schematic.
    /// </summary>
    public sealed class VisualizerViewModel : ViewModelBase
    {
        /// <summary>
        ///     Shared application context providing current stretcher instance and configuration.
        /// </summary>
        private readonly SharedContext _appContext;

        /// <summary>
        ///     Diameter of the saved-point dot rendered on the membrane, in canvas pixels.
        /// </summary>
        public static double SavedPointMarkerSize => 6;

        /// <summary>
        ///     Gets the active stretcher configuration from the shared application context.
        /// </summary>
        private StretcherConfig Config => _appContext.StretcherConfigManager.StretcherConfig;

        /// <summary>
        ///     Gets the rotation applied to the whole illustration, in degrees.
        ///     Derived from the stretcher's current <see cref="Stretcher.Stretcher.Rotation"/>,
        ///     snapped to whichever of 0° or 180° is closer.
        /// </summary>
        public int IllustrationRotation
        {
            get
            {
                var rotation = _appContext.Stretcher.Rotation % 360;
                return rotation is >= 90 and < 270 ? 180 : 0;
            }
        }

        /// <summary>
        ///     Gets the stretcher's current rotation.
        /// </summary>
        public string RotationDisplay => $"{_appContext.Stretcher.Rotation % 360}°";

        /// <summary>
        ///     Adds 180 degrees to the stretcher's current rotation.
        /// </summary>
        public IRelayCommand RotateCommand { get; }

        /// <summary>
        ///     Backing field for <see cref="IsProtocolRunning"/>.
        /// </summary>
        private bool _isProtocolRunning;

        /// <summary>
        ///     Whether a protocol is currently executing. Set by the home view model so the rotation
        ///     button can be disabled while a run is in flight without dimming the whole visualizer.
        /// </summary>
        public bool IsProtocolRunning
        {
            get => _isProtocolRunning;
            set => SetProperty(ref _isProtocolRunning, value);
        }

        /// <summary>
        ///     Gets the fixed width of the visualizer canvas in pixels.
        /// </summary>
        public static double CanvasWidth => 656;

        /// <summary>
        ///     Defines the physical width represented by the canvas in millimeters.
        ///     Used to convert real-world dimensions to pixel coordinates.
        /// </summary>
        private const double CanvasWidthInMillimeters = 164;

        /// <summary>
        ///     Gets the fixed height of the visualizer canvas in pixels.
        /// </summary>
        public static double CanvasHeight => 274;

        // --- Body geometry ---

        /// <summary>
        ///     Defines the top bar height in pixels.
        /// </summary>
        private const double TopBarH = 46;

        /// <summary>
        ///     Gets the top bar height in pixels.
        /// </summary>
        public static double TopBarHeight => TopBarH;

        /// <summary>
        ///     Gets the X position of the stretcher's body omission.
        /// </summary>
        public static double OmissionX => MillimeterToPixel(2);

        /// <summary>
        ///     Gets the Y position of the stretcher's body omission.
        /// </summary>
        public static double OmissionY => 12;

        /// <summary>
        ///     Gets the height of the stretcher's body omission.
        /// </summary>
        public static double OmissionHeight => 24;

        /// <summary>
        ///     Gets the width of the stretcher's body omission.
        /// </summary>
        public static double OmissionWidth => MillimeterToPixel(160);

        // --- Arm geometry ---

        /// <summary>
        ///     Gets the height of each membrane bracket in pixels.
        /// </summary>
        public static double BracketHeight => MillimeterToPixel(24);

        /// <summary>
        ///     Gets the fixed outer width of a bracket in pixels.
        /// </summary>
        private static double BracketOuterW => MillimeterToPixel(10);

        /// <summary>
        ///     Gets the inner width of the left bracket, derived from configuration.
        /// </summary>
        private double LeftBracketInnerW => MillimeterToPixel(Config.LeftMembraneBracketSize / 1000.0);

        /// <summary>
        ///     Gets the inner width of the right bracket, derived from configuration.
        /// </summary>
        private double RightBracketInnerW => MillimeterToPixel(Config.LeftMembraneBracketSize / 1000.0);

        /// <summary>
        ///     Gets the total rendered width of the left bracket.
        /// </summary>
        public double LeftBracketWidth => BracketOuterW + LeftBracketInnerW;

        /// <summary>
        ///     Gets the total rendered width of the right bracket.
        /// </summary>
        public double RightBracketWidth => BracketOuterW + RightBracketInnerW;

        /// <summary>
        ///     Gets the vertical stem height from the top bar down to the arm level.
        /// </summary>
        public double StemHeight => Math.Max(0, _armY - TopBarHeight);

        /// <summary>
        ///     Gets the width of each arm stem in pixels.
        /// </summary>
        public static double StemWidth => MillimeterToPixel(7.5);

        /// <summary>
        ///     Gets the X position of the left arm stem.
        /// </summary>
        public double LeftArmStemX => _leftArmBracketX + BracketOuterW - StemWidth / 2.0;

        /// <summary>
        ///     Gets the X position of the right arm stem.
        /// </summary>
        public double RightArmStemX => _rightArmBracketX + RightBracketInnerW - StemWidth / 2.0;

        /// <summary>
        ///     Gets the rendered mount cap size (square side length) in pixels.
        /// </summary>
        public static double MountCapHeight => 10;

        /// <summary>
        ///     Gets the Y position of both mount caps, centered inside the omission.
        /// </summary>
        public static double MountCapY => OmissionY + (OmissionHeight - MountCapHeight) / 2.0;

        /// <summary>
        ///     Gets the X position of the left mount cap.
        /// </summary>
        public double LeftMountCapX => _leftArmBracketX + BracketOuterW - MountCapHeight / 2.0;

        /// <summary>
        ///     Gets the X position of the right mount cap.
        /// </summary>
        public double RightMountCapX => _rightArmBracketX + RightBracketInnerW - MountCapHeight / 2.0;

        /// <summary>
        ///     Gets the rendered membrane height in pixels.
        /// </summary>
        public static double MembraneHeight => BracketHeight - 8;

        /// <summary>
        ///     Gets the current membrane width between both bracket inner edges.
        /// </summary>
        public double MembraneWidth =>
            Math.Max(0, _rightArmBracketX - (_leftArmBracketX + LeftBracketInnerW + BracketOuterW));

        /// <summary>
        ///     Gets the X position of the membrane left edge.
        /// </summary>
        public double MembraneX => _leftArmBracketX + BracketOuterW + LeftBracketInnerW;

        /// <summary>
        ///     Gets the Y position of the membrane, vertically centered on bracket height.
        /// </summary>
        public double MembraneY => _armY + (BracketHeight - MembraneHeight) / 2.0;

        /// <summary>
        ///     Gets the X coordinate of the membrane center.
        /// </summary>
        public double MembraneCenterX => MembraneX + MembraneWidth / 2.0;

        // --- Crosshair geometry ---

        /// <summary>
        ///     Gets the X coordinate for the crosshair.
        /// </summary>
        public static double CrosshairX => CanvasWidth / 2.0;

        /// <summary>
        ///     Gets the Y coordinate for the crosshair.
        /// </summary>
        public double CrosshairY => MotorYToCanvasY((Config.YMin + Config.YMax)  / 2.0) + BracketHeight / 2.0;

        /// <summary>
        ///     Gets the crosshair arm length in pixels.
        /// </summary>
        public static double CrossHairLength => 10;

        /// <summary>
        ///     Gets the signed offset for centering crosshair length around its origin.
        /// </summary>
        public static double CrossHairLengthOffset => -CrossHairLength / 2.0;

        /// <summary>
        ///     Gets the crosshair line thickness in pixels.
        /// </summary>
        public static double CrossHairThickness => 2;

        /// <summary>
        ///     Gets the signed offset for centering crosshair thickness around its origin.
        /// </summary>
        public static double CrossHairThicknessOffset => -CrossHairThickness / 2.0;

        // --- Measurement line geometry ---

        /// <summary>
        ///     Gets the thickness of the membrane measurement line.
        /// </summary>
        public static double MeasurementLineThickness => 2;

        /// <summary>
        ///     Gets the height of measurement end caps.
        /// </summary>
        public static double MeasurementLineCapHeight => 8;

        /// <summary>
        ///     Gets the Y position of the membrane measurement line.
        /// </summary>
        public double MeasurementLineY => _armY + BracketHeight + 14;

        /// <summary>
        ///     Gets the Y position of the measurement cap, centered on the line.
        /// </summary>
        public double MeasurementCapY => MeasurementLineY - (MeasurementLineCapHeight - MeasurementLineThickness) / 2.0;

        /// <summary>
        ///     Gets the X position of the right measurement end cap.
        /// </summary>
        public double MeasurementEndCapX => _rightArmBracketX - MeasurementLineThickness;

        // --- Label geometry ---

        /// <summary>
        ///     Gets the fixed width of the label block.
        /// </summary>
        public static double LabelWidth => 180;

        /// <summary>
        ///     Gets the left X position for the centered label block.
        /// </summary>
        public double LabelBlockLeftX => MembraneX + MembraneWidth / 2.0 - LabelWidth / 2.0;

        /// <summary>
        ///     Gets the Y position of the percentage label.
        /// </summary>
        public double PercentageLabelY => _armY + BracketHeight + 22;

        /// <summary>
        ///     Gets the Y position of the millimeter label.
        /// </summary>
        public double MillimetersLabelY => _armY + BracketHeight + 44;

        // --- Backing fields for properties ---

        /// <summary>
        ///     Stores the current Y motor position in steps.
        /// </summary>
        private int _motorY;

        /// <summary>
        ///     Stores the current X motor position of the left arm in steps.
        /// </summary>
        private int _motorLeftX;

        /// <summary>
        ///     Stores the current X motor position of the right arm in steps.
        /// </summary>
        private int _motorRightX;

        /// <summary>
        ///     Holds the formatted stretch percentage string displayed in the UI.
        /// </summary>
        private string _stretchPercentageDisplay = "0.0%";

        /// <summary>
        ///     Holds the formatted stretch distance string in millimeters displayed in the UI.
        /// </summary>
        private string _stretchMillimetersDisplay = "0mm";

        /// <summary>
        ///     Stores the X position of the left arm bracket on the canvas.
        /// </summary>
        private double _leftArmBracketX;

        /// <summary>
        ///     Stores the X position of the right arm bracket on the canvas.
        /// </summary>
        private double _rightArmBracketX;

        /// <summary>
        ///     Stores the Y position of the arms on the canvas.
        /// </summary>
        private double _armY;


        // --- Motor values ---

        /// <summary>
        ///     Gets the latest Y motor position in steps.
        /// </summary>
        public int MotorY
        {
            get => _motorY;
            private set => SetProperty(ref _motorY, value);
        }

        /// <summary>
        ///     Gets the latest left-arm X motor position in steps.
        /// </summary>
        public int MotorLeftX
        {
            get => _motorLeftX;
            private set
            {
                if (!SetProperty(ref _motorLeftX, value))
                    return;

                OnPropertyChanged(nameof(DisplayLeftX));
                OnPropertyChanged(nameof(DisplayRightX));
            }
        }

        /// <summary>
        ///     Gets the latest right-arm X motor position in steps.
        /// </summary>
        public int MotorRightX
        {
            get => _motorRightX;
            private set
            {
                if (!SetProperty(ref _motorRightX, value))
                    return;

                OnPropertyChanged(nameof(DisplayLeftX));
                OnPropertyChanged(nameof(DisplayRightX));
            }
        }

        /// <summary>
        ///     Gets the motor X position for the motor on the left side in the visualistaion.
        /// </summary>
        public int DisplayLeftX => IllustrationRotation == 180 ? MotorRightX : MotorLeftX;

        /// <summary>
        ///     Gets the motor X position for the motor on the right side in the visualistaion.
        /// </summary>
        public int DisplayRightX => IllustrationRotation == 180 ? MotorLeftX : MotorRightX;

        // --- Geometry properties with dependent notifications ---

        /// <summary>
        ///     Gets the left bracket anchor X position and notifies dependent geometry properties on change.
        /// </summary>
        public double LeftArmBracketX
        {
            get => _leftArmBracketX;
            private set
            {
                if (!SetProperty(ref _leftArmBracketX, value))
                    return;

                OnPropertyChanged(nameof(LeftArmStemX));
                OnPropertyChanged(nameof(LeftMountCapX));
                OnPropertyChanged(nameof(LabelBlockLeftX));
                OnPropertyChanged(nameof(LeftBracketInnerW));
                OnPropertyChanged(nameof(RightBracketInnerW));
                OnPropertyChanged(nameof(LeftBracketWidth));
                OnPropertyChanged(nameof(RightBracketWidth));
                OnPropertyChanged(nameof(MembraneX));
                OnPropertyChanged(nameof(MembraneWidth));
                OnPropertyChanged(nameof(MembraneCenterX));
            }
        }

        /// <summary>
        ///     Gets the right bracket anchor X position and notifies dependent geometry properties on change.
        /// </summary>
        public double RightArmBracketX
        {
            get => _rightArmBracketX;
            private set
            {
                if (!SetProperty(ref _rightArmBracketX, value))
                    return;

                OnPropertyChanged(nameof(RightArmStemX));
                OnPropertyChanged(nameof(RightMountCapX));
                OnPropertyChanged(nameof(MeasurementEndCapX));
                OnPropertyChanged(nameof(LabelBlockLeftX));
                OnPropertyChanged(nameof(LeftBracketInnerW));
                OnPropertyChanged(nameof(RightBracketInnerW));
                OnPropertyChanged(nameof(LeftBracketWidth));
                OnPropertyChanged(nameof(RightBracketWidth));
                OnPropertyChanged(nameof(MembraneX));
                OnPropertyChanged(nameof(MembraneWidth));
                OnPropertyChanged(nameof(MembraneCenterX));
            }
        }

        /// <summary>
        ///     Gets the arm Y position and notifies all vertically dependent UI properties on change.
        /// </summary>
        public double ArmY
        {
            get => _armY;
            private set
            {
                if (!SetProperty(ref _armY, value))
                    return;

                OnPropertyChanged(nameof(StemHeight));
                OnPropertyChanged(nameof(MembraneY));
                OnPropertyChanged(nameof(MeasurementLineY));
                OnPropertyChanged(nameof(MeasurementCapY));
                OnPropertyChanged(nameof(PercentageLabelY));
                OnPropertyChanged(nameof(MillimetersLabelY));
            }
        }

        // --- Display strings ---

        /// <summary>
        ///     Gets the formatted stretch percentage string shown in the UI.
        /// </summary>
        public string StretchPercentageDisplay
        {
            get => _stretchPercentageDisplay;
            private set => SetProperty(ref _stretchPercentageDisplay, value);
        }

        /// <summary>
        ///     Gets the formatted stretch distance string in millimeters shown in the UI.
        /// </summary>
        public string StretchMillimetersDisplay
        {
            get => _stretchMillimetersDisplay;
            private set => SetProperty(ref _stretchMillimetersDisplay, value);
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="VisualizerViewModel"/> class.
        ///     Immediately loads the current stretcher state into all bindable properties.
        /// </summary>
        /// <param name="appContext">
        ///     Shared context containing stretcher state and configuration services.
        /// </param>
        /// <param name="savedPoints">
        ///     Saved points view model whose items drive the markers overlaid on the membrane.
        /// </param>
        public VisualizerViewModel(SharedContext appContext, SavedPointsViewModel savedPoints)
        {
            _appContext = appContext;

            RotateCommand = new RelayCommand(Rotate180);

            Markers = [];
            HighlightedMarkers = [];
            foreach (var item in savedPoints.Points)
                AddMarkerFor(item);
            savedPoints.Points.CollectionChanged += OnSavedPointsChanged;

            UpdateStatus();
        }

        /// <summary>
        ///     Bindable markers rendered on top of the membrane for non-highlighted saved points.
        ///     Rendered beneath the crosshair and measurement line in XAML order.
        /// </summary>
        public ObservableCollection<SavedPointMarkerViewModel> Markers { get; }

        /// <summary>
        ///     Bindable markers for the currently highlighted (selected or hovered) saved points.
        ///     Rendered as the last children of the outer canvas so they sit above every other element.
        /// </summary>
        public ObservableCollection<SavedPointMarkerViewModel> HighlightedMarkers { get; }

        /// <summary>
        ///     Keeps <see cref="Markers"/> in sync with <see cref="SavedPointsViewModel.Points"/>.
        /// </summary>
        private void OnSavedPointsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add when e.NewItems is not null:
                    foreach (SavedPointItemModel item in e.NewItems)
                        AddMarkerFor(item);
                    break;
                case NotifyCollectionChangedAction.Remove when e.OldItems is not null:
                    foreach (SavedPointItemModel item in e.OldItems)
                        RemoveMarkerFor(item);
                    break;
                case NotifyCollectionChangedAction.Reset:
                    foreach (var marker in Markers)
                        marker.Item.PropertyChanged -= OnItemPropertyChanged;
                    foreach (var marker in HighlightedMarkers)
                        marker.Item.PropertyChanged -= OnItemPropertyChanged;
                    Markers.Clear();
                    HighlightedMarkers.Clear();
                    break;
            }
        }

        /// <summary>
        ///     Creates a marker for <paramref name="item"/>, places it in the collection matching its
        ///     current highlight state, and subscribes to its highlight changes.
        /// </summary>
        private void AddMarkerFor(SavedPointItemModel item)
        {
            var marker = new SavedPointMarkerViewModel(item);
            UpdateMarkerPosition(marker);
            item.PropertyChanged += OnItemPropertyChanged;
            (item.IsHighlighted ? HighlightedMarkers : Markers).Add(marker);
        }

        /// <summary>
        ///     Removes the marker wrapping <paramref name="item"/> from whichever collection holds it
        ///     and unsubscribes from its property changes.
        /// </summary>
        private void RemoveMarkerFor(SavedPointItemModel item)
        {
            item.PropertyChanged -= OnItemPropertyChanged;
            if (!TryRemove(Markers, item))
                TryRemove(HighlightedMarkers, item);
        }

        /// <summary>
        ///     Tries to remove the first marker whose underlying saved-point item matches the given item reference.
        /// </summary>
        /// <param name="collection">The marker collection to search and modify.</param>
        /// <param name="item">The saved-point item instance to match by reference identity.</param>
        /// <returns>
        /// <c>true</c> if a matching marker was found and removed; otherwise, <c>false</c>.
        /// </returns>
        private static bool TryRemove(ObservableCollection<SavedPointMarkerViewModel> collection, SavedPointItemModel item)
        {
            for (var i = 0; i < collection.Count; i++)
            {
                if (!ReferenceEquals(collection[i].Item, item)) continue;
                collection.RemoveAt(i);
                return true;
            }
            return false;
        }

        /// <summary>
        ///     Moves a marker between <see cref="Markers"/> and <see cref="HighlightedMarkers"/> whenever
        ///     its underlying item's <see cref="SavedPointItemModel.IsHighlighted"/> changes.
        /// </summary>
        private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(SavedPointItemModel.IsHighlighted))
                return;

            var item = (SavedPointItemModel)sender!;
            var from = item.IsHighlighted ? Markers : HighlightedMarkers;
            var to = item.IsHighlighted ? HighlightedMarkers : Markers;
            for (var i = 0; i < from.Count; i++)
            {
                if (!ReferenceEquals(from[i].Item, item)) continue;
                var marker = from[i];
                from.RemoveAt(i);
                to.Add(marker);
                return;
            }
        }

        /// <summary>
        ///     Recomputes canvas coordinates for every marker.
        /// </summary>
        private void RecomputeMarkerPositions()
        {
            foreach (var marker in Markers)
                UpdateMarkerPosition(marker);
            foreach (var marker in HighlightedMarkers)
                UpdateMarkerPosition(marker);
        }

        /// <summary>
        ///     Maps a marker's saved ratios to the current canvas coordinates.
        /// </summary>
        private void UpdateMarkerPosition(SavedPointMarkerViewModel marker)
        {
            var xRatio = marker.Item.XRatio;
            var yRatio = marker.Item.YRatio;

            var x = MembraneX + xRatio * MembraneWidth;
            var yMinPx = MotorYToCanvasY(Config.YMin);
            var yMaxPx = MotorYToCanvasY(Config.YMax);
            var y = ArmY + BracketHeight / 2.0 + (0.5 - yRatio) * (yMaxPx - yMinPx);

            marker.CanvasX = x - SavedPointMarkerSize / 2.0;
            marker.CanvasY = y - SavedPointMarkerSize / 2.0;
        }

        /// <summary>
        ///     Adds 180 degrees to the stretcher's rotation.
        /// </summary>
        private void Rotate180()
        {
            _appContext.Stretcher.Rotation = (_appContext.Stretcher.Rotation + 180) % 360;
            OnPropertyChanged(nameof(IllustrationRotation));
            OnPropertyChanged(nameof(RotationDisplay));
            OnPropertyChanged(nameof(DisplayLeftX));
            OnPropertyChanged(nameof(DisplayRightX));
        }

        /// <summary>
        ///     Reads the current stretcher state and refreshes all arm-related properties.
        /// </summary>
        public void UpdateStatus()
        {
            Dispatcher.UIThread.Post(() =>
            {
                var stretcher = _appContext.Stretcher;
                var positions = stretcher.MotorPositions;
                var config = _appContext.StretcherConfigManager.StretcherConfig;

                MotorLeftX = positions.LeftArmX;
                MotorRightX = positions.RightArmX;
                MotorY = positions.Y;

                var percent = stretcher.GetCurrentStretchPercentage();
                if (!float.IsPositiveInfinity(percent))
                    StretchPercentageDisplay = percent.ToString("F1", CultureInfo.InvariantCulture) + "%";
                else
                    StretchPercentageDisplay = "100% not set";

                var stretchMm = stretcher.GetStretchableSteps() * config.MicrometersPerStep / 1000.0;
                StretchMillimetersDisplay = stretchMm.ToString("F1", CultureInfo.InvariantCulture) + "mm";

                LeftArmBracketX = MotorXToCanvasX(MotorLeftX, true) - BracketOuterW;
                RightArmBracketX = MotorXToCanvasX(MotorRightX, false) - RightBracketInnerW;
                ArmY = MotorYToCanvasY(MotorY);

                OnPropertyChanged(nameof(IllustrationRotation));
                OnPropertyChanged(nameof(RotationDisplay));
                OnPropertyChanged(nameof(DisplayLeftX));
                OnPropertyChanged(nameof(DisplayRightX));

                RecomputeMarkerPositions();
            });
        }

        /// <summary>
        ///     Converts a horizontal motor position from steps to a canvas X coordinate.
        ///     The mapping is symmetric around the canvas center and depends on arm side.
        /// </summary>
        /// <param name="steps">Motor position in steps.</param>
        /// <param name="isLeftArm">
        ///     <c>true</c> for the left arm (negative offset),
        ///     <c>false</c> for the right arm (positive offset).
        /// </param>
        /// <returns>The corresponding X coordinate on the canvas in pixels.</returns>
        private double MotorXToCanvasX(double steps, bool isLeftArm)
        {
            var horizontalCanvasCenter = CanvasWidth / 2.0;
            var distanceFromCenter =
                MillimeterToPixel((steps * Config.MicrometersPerStep + Config.GapBetweenArmsRange / 2.0) / 1000);
            return horizontalCanvasCenter + (isLeftArm ? -distanceFromCenter : distanceFromCenter);
        }

        /// <summary>
        ///     Converts the vertical motor position from steps to a canvas Y coordinate.
        /// </summary>
        /// <param name="steps">Vertical motor position in steps.</param>
        /// <returns>The corresponding Y coordinate on the canvas in pixels.</returns>
        private double MotorYToCanvasY(double steps)
        {
            var verticalTop = TopBarHeight + 20;
            var distance = MillimeterToPixel(steps * Config.MicrometersPerStep / 1000);
            return verticalTop + distance;
        }

        /// <summary>
        ///     Converts a real-world distance in millimeters to a canvas pixel distance.
        /// </summary>
        /// <param name="mm">Distance in millimeters.</param>
        /// <returns>The scaled distance in pixels.</returns>
        private static double MillimeterToPixel(double mm)
        {
            return CanvasWidth / CanvasWidthInMillimeters * mm;
        }
    }

