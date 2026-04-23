using StretcherUI.ViewModels;
using Xunit;

namespace StretcherUI.Tests.ViewModels;

public class NavTabItemViewModelTests
{
    [Fact]
    public void Constructor_SetsTitle()
    {
        var vm = new NavTabItemViewModel("Home", () => { });

        Assert.Equal("Home", vm.Title);
    }

    [Fact]
    public void SetVisualState_UpdatesAllFlags()
    {
        var vm = new NavTabItemViewModel("Tab", () => { });

        vm.SetVisualState(isActive: true, isBeforeActive: false, isAfterActive: false);

        Assert.True(vm.IsActive);
        Assert.False(vm.IsBeforeActive);
        Assert.False(vm.IsAfterActive);
    }

    [Fact]
    public void SetVisualState_RaisesPropertyChanged()
    {
        var vm = new NavTabItemViewModel("Tab", () => { });
        var changedProperties = new List<string>();
        vm.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName!);

        vm.SetVisualState(isActive: true, isBeforeActive: true, isAfterActive: true);

        Assert.Contains(nameof(NavTabItemViewModel.IsActive), changedProperties);
        Assert.Contains(nameof(NavTabItemViewModel.IsBeforeActive), changedProperties);
        Assert.Contains(nameof(NavTabItemViewModel.IsAfterActive), changedProperties);
    }

    [Fact]
    public void SelectCommand_InvokesCallback()
    {
        var wasInvoked = false;
        var vm = new NavTabItemViewModel("Tab", () => wasInvoked = true);

        vm.SelectCommand.Execute(null);

        Assert.True(wasInvoked);
    }
}
