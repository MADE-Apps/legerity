// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Legerity.Android.Elements.Core;
using NUnit.Framework;
using OpenQA.Selenium.Appium;
using Shouldly;
using AndroidSwitch = Legerity.Android.Elements.Core.Switch;

namespace Legerity.Android.Tests;

[TestFixture]
[NonParallelizable]
internal class ControlTests : LegerityTestClass
{
    [SetUp]
    public void StartFixture()
    {
        var fixture = Environment.GetEnvironmentVariable("LEGERITY_ANDROID_FIXTURE_APK");
        if (string.IsNullOrEmpty(fixture) || !File.Exists(fixture))
        {
            throw new InvalidOperationException("Set LEGERITY_ANDROID_FIXTURE_APK to the APK built by Fixtures/BuildFixture.ps1.");
        }

        this.StartApp(new AndroidAppManagerOptions(Path.GetFullPath(fixture))
        {
            DriverUri = Environment.GetEnvironmentVariable("LEGERITY_ANDROID_DRIVER_URI") ?? "http://127.0.0.1:4723",
            DeviceId = Environment.GetEnvironmentVariable("LEGERITY_ANDROID_UDID"),
            ImplicitWait = TimeSpan.FromSeconds(5),
            AdditionalOptions = [("adbExecTimeout", 60_000), ("uiautomator2ServerLaunchTimeout", 60_000)],
        });
    }

    [TearDown]
    public void StopFixture() => this.StopApp(false);

    [Test]
    public void ShouldSetAppendAndClearText()
    {
        var edit = new EditText(FindControl("editText1"));
        edit.IsEnabled.ShouldBeTrue();
        edit.SetText("Hello, World!");
        edit.Text.ShouldBe("Hello, World!");
        edit.AppendText(" And more text after!");
        edit.Text.ShouldBe("Hello, World! And more text after!");
        edit.ClearText();
        edit.Text.ShouldBeEmpty();
    }

    [Test]
    public void ShouldToggleButton()
    {
        var button = new ToggleButton(FindControl("toggleButton1"));
        button.IsEnabled.ShouldBeTrue();
        button.ToggleOn();
        button.IsOn.ShouldBeTrue();
        button.ToggleOff();
        button.IsOn.ShouldBeFalse();
    }

    [Test]
    public void ShouldCheckAndUncheck()
    {
        var box = new CheckBox(FindControl("checkBox1"));
        box.IsEnabled.ShouldBeTrue();
        box.CheckOn();
        box.IsChecked.ShouldBeTrue();
        box.CheckOff();
        box.IsChecked.ShouldBeFalse();
    }

    [Test]
    public void ShouldSelectRadioButton()
    {
        var radio = new RadioButton(FindControl("radioButton1"));
        radio.IsEnabled.ShouldBeTrue();
        radio.IsSelected.ShouldBeFalse();
        radio.Click();
        radio.IsSelected.ShouldBeTrue();
    }

    [Test]
    public void ShouldToggleSwitch()
    {
        var toggle = new AndroidSwitch(FindControl("switch1"));
        toggle.IsEnabled.ShouldBeTrue();
        toggle.ToggleOn();
        toggle.IsOn.ShouldBeTrue();
        toggle.ToggleOff();
        toggle.IsOn.ShouldBeFalse();
    }

    [Test]
    public void ShouldSelectSpinnerItem()
    {
        var spinner = new Spinner(FindControl("spinner1"));
        spinner.IsEnabled.ShouldBeTrue();
        spinner.SelectItem("Austria");
        spinner.SelectedItem.ShouldBe("Austria");
    }

    [Test]
    public void ShouldReadLabel()
    {
        var text = new TextView(FindControl("textView1"));
        text.IsEnabled.ShouldBeTrue();
        text.Text.ShouldBe("Hello World!");
    }

    [Test]
    public void ShouldSelectDate()
    {
        var picker = new DatePicker(FindControl("datePicker1"));
        picker.IsEnabled.ShouldBeTrue();
        var selected = picker.SelectedDate.Date;
        var target = new DateTime(selected.Year, selected.Month, selected.Day == 15 ? 16 : 15);
        picker.SetDate(target);
        picker.SelectedDate.Date.ShouldBe(target);
    }

    private static AppiumElement FindControl(string id) => (AppiumElement)App.FindElement(MobileBy.Id($"com.legerity.testfixture:id/{id}"));
}
