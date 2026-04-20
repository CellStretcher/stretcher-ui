using System;
    using System.Globalization;
    using Avalonia.Threading;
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
        ///     Gets the active stretcher configuration from the shared application context.
        /// </summary>
        private StretcherConfig Config => _appContext.StretcherConfigManager.StretcherConfig;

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
            private set => SetProperty(ref _motorLeftX, value);
        }

        /// <summary>
        ///     Gets the latest right-arm X motor position in steps.
        /// </summary>
        public int MotorRightX
        {
            get => _motorRightX;
            private set => SetProperty(ref _motorRightX, value);
        }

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
        public VisualizerViewModel(SharedContext appContext)
        {
            _appContext = appContext;
            UpdateStatus();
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

