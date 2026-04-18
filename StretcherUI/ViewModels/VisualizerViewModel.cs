using System;
using System.Globalization;
using Avalonia.Threading;
using Stretcher.Models;
using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state for the top-left stretcher visualization: motor position labels,
///     stretch percentage and millimetre readouts, and the pixel coordinates used by
///     <see cref="Views.VisualizerView"/> to position the arms and membrane on a
///     fixed-size canvas.
/// </summary>
public sealed class VisualizerViewModel : ViewModelBase
{
    private StretcherConfig Config => _appContext.StretcherConfigManager.StretcherConfig;

    public static double CanvasWidth => 656;
    private const double CanvasWidthInMillimeters = 164;
    public static double CanvasHeight => 274;
    private const double TopBarH = 46;
    public static double TopBarHeight => TopBarH;
    public static double PillX => MillimetersToCanvas(2);
    public static double PillY => 12;
    public static double PillHeight => 24;
    public static double PillWidth => MillimetersToCanvas(160);

    public static double BracketHeight => MillimetersToCanvas(24);
    private static double BracketOuterW => MillimetersToCanvas(10);
    private double LeftBracketInnerW => MillimetersToCanvas(Config.LeftMembraneBracketSize / 1000.0);
    private double RightBracketInnerW => MillimetersToCanvas(Config.LeftMembraneBracketSize / 1000.0);
    public double LeftBracketWidth => BracketOuterW + LeftBracketInnerW;
    public double RightBracketWidth => BracketOuterW + RightBracketInnerW;

    public double StemHeight => Math.Max(0, _armY - TopBarHeight);
    public static double StemWidth => MillimetersToCanvas(7.5);
    public double LeftArmStemX => _leftArmBracketX + BracketOuterW - StemWidth / 2.0;
    public double RightArmStemX => _rightArmBracketX + RightBracketInnerW - StemWidth / 2.0;

    public static double MountCapHeight => 10;
    public static double MountCapY => PillY + (PillHeight - MountCapHeight) / 2.0;
    public double LeftMountCapX => _leftArmBracketX + BracketOuterW - MountCapHeight / 2.0;
    public double RightMountCapX => _rightArmBracketX + RightBracketInnerW - MountCapHeight / 2.0;

    public static double MembraneHeight => BracketHeight - 8;
    public double MembraneWidth =>
        Math.Max(0, _rightArmBracketX - (_leftArmBracketX + LeftBracketInnerW + BracketOuterW));
    public double MembraneX => _leftArmBracketX + BracketOuterW + LeftBracketInnerW;
    public double MembraneY => _armY + (BracketHeight - MembraneHeight) / 2.0;
    public double MembraneCenterX => MembraneX + MembraneWidth / 2.0;

    public static double CrosshairX => CanvasWidth / 2.0;
    public double CrosshairY => MotorYToCanvasY((Config.YMin + Config.YMax)  / 2.0) + BracketHeight / 2.0;
    public static double CrossHairLength => 10;
    public static double CrossHairLengthOffset => -CrossHairLength / 2.0;
    public static double CrossHairThickness => 2;
    public static double CrossHairThicknessOffset => -CrossHairThickness / 2.0;

    public static double MeasurementLineThickness => 2;
    public static double MeasurementLineCapHeight => 8;
    public double MeasurementLineY => _armY + BracketHeight + 14;
    public double MeasurementCapY => MeasurementLineY - (MeasurementLineCapHeight - MeasurementLineThickness) / 2.0;
    public double MeasurementEndCapX => _rightArmBracketX - MeasurementLineThickness;

    public static double LabelWidth => 180;
    public double LabelBlockLeftX => MembraneX + MembraneWidth / 2.0 - LabelWidth / 2.0;
    public double PercentageLabelY => _armY + BracketHeight + 22;
    public double MillimetersLabelY => _armY + BracketHeight + 44;

    private readonly SharedContext _appContext;

    private int _motorY;
    private int _motorLeftX;
    private int _motorRightX;
    private string _stretchPercentageDisplay = "0.0%";
    private string _stretchMillimetersDisplay = "0mm";
    private double _leftArmBracketX;
    private double _rightArmBracketX;
    private double _armY = TopBarH + 14;

    public VisualizerViewModel(SharedContext appContext)
    {
        _appContext = appContext;
        UpdateStatus();
    }

    private double MotorXToCanvasX(double steps, bool isLeftArm)
    {
        var horizontalCanvasCenter = CanvasWidth / 2.0;
        var distanceFromCenter =
            MillimetersToCanvas((steps * Config.MicrometersPerStep + Config.GapBetweenArmsRange / 2.0) / 1000);
        return horizontalCanvasCenter + (isLeftArm ? -distanceFromCenter : distanceFromCenter);
    }

    private double MotorYToCanvasY(double steps)
    {
        var verticalTop = TopBarHeight + 20;
        var distance = MillimetersToCanvas(steps * Config.MicrometersPerStep / 1000);
        return verticalTop + distance;
    }

    private static double MillimetersToCanvas(double mm)
    {
        return CanvasWidth / CanvasWidthInMillimeters * mm;
    }

    // --- Motor values ---
    public int MotorY
    {
        get => _motorY;
        private set => SetProperty(ref _motorY, value);
    }

    public int MotorLeftX
    {
        get => _motorLeftX;
        private set => SetProperty(ref _motorLeftX, value);
    }

    public int MotorRightX
    {
        get => _motorRightX;
        private set => SetProperty(ref _motorRightX, value);
    }

    public string StretchPercentageDisplay
    {
        get => _stretchPercentageDisplay;
        private set => SetProperty(ref _stretchPercentageDisplay, value);
    }

    public string StretchMillimetersDisplay
    {
        get => _stretchMillimetersDisplay;
        private set => SetProperty(ref _stretchMillimetersDisplay, value);
    }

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

    /// <summary>
    ///     Reads the current stretcher state and refreshes all arm-related display properties.
    ///     Body-related properties never change. Safe to call from any thread.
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
}
