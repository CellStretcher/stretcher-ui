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

    private const double CanvasW = 656;
    private const double CanvasWInMillimeters = 164;
    private const double CanvasH = 274;

    private const double TopBarH = 46;

    private double PillX => MillimetersToCanvas(2);
    private const double PillY = 12;
    private const double PillH = 24;
    private double PillW => MillimetersToCanvas(160);
    private double BracketW => MillimetersToCanvas(20);
    private double BracketH => MillimetersToCanvas(24);
    private double StemW => MillimetersToCanvas(7.5);
    public double MountCapHeight => 10;

    private const double ArmBlockYMin = TopBarH + 14;

    private const double StemTopYConst = TopBarH;
    private double MountCapYConst => PillY + (PillH - MountCapHeight) / 2.0;

    private const double LabelBlockWidth = 180;

    private readonly SharedContext _appContext;

    private int _motorY;
    private int _motorLeftX;
    private int _motorRightX;
    private string _stretchPercentageDisplay = "0.0%";
    private string _stretchMillimetersDisplay = "0mm";
    private double _leftArmBlockX;
    private double _rightArmBlockX;
    private double _armBlockY = ArmBlockYMin;

    public VisualizerViewModel(SharedContext appContext)
    {
        _appContext = appContext;
        UpdateStatus();
    }

    private double MotorXToCanvasX(double steps, bool isLeftArm)
    {
        var horizontalCanvasCenter = CanvasW / 2.0;
        var distanceFromCenter =
            MillimetersToCanvas((steps * Config.MicrometersPerStep + Config.GapBetweenArmsRange / 2.0) / 1000);
        return horizontalCanvasCenter + (isLeftArm ? -distanceFromCenter : distanceFromCenter);
    }

    private double MotorYToCanvasY(double steps)
    {
        var verticalTop = TopBarH + 20;
        var distance = MillimetersToCanvas(steps * Config.MicrometersPerStep / 1000);
        return verticalTop + distance;
    }

    private double MillimetersToCanvas(double mm)
    {
        return CanvasW / CanvasWInMillimeters * mm;
    }

    // --- Canvas and body (static) ---
    public double CanvasWidth => CanvasW;
    public double CanvasHeight => CanvasH;
    public double TopBarWidth => CanvasW;
    public double TopBarHeight => TopBarH;
    public double PillLeft => PillX;
    public double PillTop => PillY;
    public double PillWidth => PillW;
    public double PillHeight => PillH;

    // --- Arm static metrics ---
    public double BracketWidth => BracketW;
    public double BracketHeight => BracketH;
    public double StemWidth => StemW;
    public double MountCapY => MountCapYConst;
    public double StemTopY => StemTopYConst;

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

    // --- Arm animated properties ---
    public double LeftArmBlockX
    {
        get => _leftArmBlockX;
        private set
        {
            if (SetProperty(ref _leftArmBlockX, value))
            {
                OnPropertyChanged(nameof(LeftArmStemX));
                OnPropertyChanged(nameof(LeftMountCapX));
                OnPropertyChanged(nameof(MembraneX));
                OnPropertyChanged(nameof(MembraneWidth));
                OnPropertyChanged(nameof(MembraneCenterX));
                OnPropertyChanged(nameof(LabelBlockLeftX));
            }
        }
    }

    public double RightArmBlockX
    {
        get => _rightArmBlockX;
        private set
        {
            if (SetProperty(ref _rightArmBlockX, value))
            {
                OnPropertyChanged(nameof(RightArmStemX));
                OnPropertyChanged(nameof(RightMountCapX));
                OnPropertyChanged(nameof(MembraneWidth));
                OnPropertyChanged(nameof(MembraneCenterX));
                OnPropertyChanged(nameof(MeasurementEndCapX));
                OnPropertyChanged(nameof(LabelBlockLeftX));
            }
        }
    }

    public double ArmBlockY
    {
        get => _armBlockY;
        private set
        {
            if (SetProperty(ref _armBlockY, value))
            {
                OnPropertyChanged(nameof(StemHeight));
                OnPropertyChanged(nameof(MembraneY));
                OnPropertyChanged(nameof(MeasurementLineY));
                OnPropertyChanged(nameof(MeasurementCapY));
                OnPropertyChanged(nameof(PercentageLabelY));
                OnPropertyChanged(nameof(MillimetersLabelY));
            }
        }
    }


    public static double CrossHairLength => 10;
    public static double CrossHairLengthOffset => -CrossHairLength / 2.0;
    public static double CrossHairThickness => 2;
    public static double CrossHairThicknessOffset => -CrossHairThickness / 2.0;
    public double CrosshairX => CanvasW / 2.0;
    public double CrosshairY => MotorYToCanvasY((Config.YMin + Config.YMax)  / 2.0) + BracketHeight / 2.0;
    public double LeftArmStemX => _leftArmBlockX + (BracketW - StemW) / 2.0;
    public double RightArmStemX => _rightArmBlockX + (BracketW - StemW) / 2.0;
    public double LeftMountCapX => _leftArmBlockX + (BracketW - MountCapHeight) / 2.0;
    public double RightMountCapX => _rightArmBlockX + (BracketW - MountCapHeight) / 2.0;
    public double StemHeight => Math.Max(0, _armBlockY - StemTopYConst);

    public double MembraneHeight => BracketHeight - 8;
    public double MembraneWidth => Math.Max(0, _rightArmBlockX - (_leftArmBlockX + BracketW));
    public double MembraneX => _leftArmBlockX + BracketW;
    public double MembraneY => _armBlockY + (BracketHeight - MembraneHeight) / 2.0;
    public double MembraneCenterX => MembraneX + MembraneWidth / 2.0;

    public double MeasurementLineThickness => 2;
    public double MeasurementLineCapHeight => 8;
    public double MeasurementLineY => _armBlockY + BracketH + 14;
    public double MeasurementCapY => MeasurementLineY - (MeasurementLineCapHeight - MeasurementLineThickness) / 2.0;
    public double MeasurementEndCapX => _rightArmBlockX - MeasurementLineThickness;

    public double LabelBlockLeftX => MembraneX + MembraneWidth / 2.0 - LabelBlockWidth / 2.0;
    public double PercentageLabelY => _armBlockY + BracketH + 22;
    public double MillimetersLabelY => _armBlockY + BracketH + 44;
    public double LabelWidth => LabelBlockWidth;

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

            LeftArmBlockX = MotorXToCanvasX(MotorLeftX, true) - BracketW / 2.0;
            RightArmBlockX = MotorXToCanvasX(MotorRightX, false) - BracketW / 2.0;
            ArmBlockY = MotorYToCanvasY(MotorY);
        });
    }
}
