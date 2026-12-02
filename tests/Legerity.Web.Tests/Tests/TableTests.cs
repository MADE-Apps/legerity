using Legerity.Web.Elements.Core;
using Legerity.Web.Tests.Pages;
using OpenQA.Selenium;
using Shouldly;

namespace Legerity.Web.Tests.Tests;

[TestFixtureSource(nameof(PlatformOptions))]
[Parallelizable(ParallelScope.All)]
internal class TableTests : W3SchoolsBaseTestClass
{
    private static readonly string WebApplication = LocalWebFixture.Url;

    public TableTests(AppManagerOptions options)
        : base(options)
    {
    }

    /// <summary>
    /// Gets the platform options to run tests on.
    /// </summary>
    protected static IEnumerable<AppManagerOptions> PlatformOptions => new List<AppManagerOptions>
    {
        new WebAppManagerOptions(
            WebAppDriverType.Chrome,
            Path.Combine(Environment.CurrentDirectory))
        {
            Maximize = true, Url = WebApplication, ImplicitWait = ImplicitWait, DriverOptions = ConfigureChromeOptions()
        }
    };

    [Test]
    public void ShouldGetTableHeaders()
    {
        // Arrange
        WebDriver app = this.StartApp();

        TablePage tablePage = new TablePage(app)
            .AcceptCookies<TablePage>()
            .SwitchToContentFrame<TablePage>();

        // Act
        IEnumerable<string> headers = tablePage.Table.Headers;

        // Assert
        headers.Count().ShouldBe(3);
        headers.ShouldContain("Company");
        headers.ShouldContain("Contact");
        headers.ShouldContain("Country");
    }

    [Test]
    public void ShouldGetTableRows()
    {
        // Arrange
        WebDriver app = this.StartApp();

        TablePage tablePage = new TablePage(app)
            .AcceptCookies<TablePage>()
            .SwitchToContentFrame<TablePage>();

        // Act
        IEnumerable<TableRow> rows = tablePage.Table.Rows;

        // Assert
        rows.Count().ShouldBe(7);
    }

    [Test]
    public void ShouldGetDataTableRows()
    {
        // Arrange
        WebDriver app = this.StartApp();

        TablePage tablePage = new TablePage(app)
            .AcceptCookies<TablePage>()
            .SwitchToContentFrame<TablePage>();

        // Act
        IEnumerable<TableRow> rows = tablePage.Table.DataRows;

        // Assert
        rows.Count().ShouldBe(6);
    }

    [Test]
    public void ShouldGetRowDataByIndex()
    {
        // Arrange
        WebDriver app = this.StartApp();

        TablePage tablePage = new TablePage(app)
            .AcceptCookies<TablePage>()
            .SwitchToContentFrame<TablePage>();

        // Act
        IReadOnlyDictionary<string, string> rowData = tablePage.Table.GetRowDataByIndex(0);

        // Assert
        rowData.Count.ShouldBe(3);
        rowData["Company"].ShouldBe("Alfreds Futterkiste");
        rowData["Contact"].ShouldBe("Maria Anders");
        rowData["Country"].ShouldBe("Germany");
    }

    [Test]
    public void ShouldGetColumnDataByIndex()
    {
        // Arrange
        WebDriver app = this.StartApp();

        TablePage tablePage = new TablePage(app)
            .AcceptCookies<TablePage>()
            .SwitchToContentFrame<TablePage>();

        // Act
        IEnumerable<string> columnData = tablePage.Table.GetColumnDataByIndex(0);

        // Assert
        columnData.Count().ShouldBe(6);
        columnData.ShouldContain("Alfreds Futterkiste");
        columnData.ShouldContain("Centro comercial Moctezuma");
        columnData.ShouldContain("Ernst Handel");
        columnData.ShouldContain("Island Trading");
        columnData.ShouldContain("Laughing Bacchus Winecellars");
        columnData.ShouldContain("Magazzini Alimentari Riuniti");
    }

    [Test]
    public void ShouldGetColumnDataByHeader()
    {
        // Arrange
        WebDriver app = this.StartApp();

        TablePage tablePage = new TablePage(app)
            .AcceptCookies<TablePage>()
            .SwitchToContentFrame<TablePage>();

        // Act
        IEnumerable<string> columnData = tablePage.Table.GetColumnDataByHeader("Company");

        // Assert
        columnData.Count().ShouldBe(6);
        columnData.ShouldContain("Alfreds Futterkiste");
        columnData.ShouldContain("Centro comercial Moctezuma");
        columnData.ShouldContain("Ernst Handel");
        columnData.ShouldContain("Island Trading");
        columnData.ShouldContain("Laughing Bacchus Winecellars");
        columnData.ShouldContain("Magazzini Alimentari Riuniti");
    }

    [Test]
    public void ShouldKeepTheTableAliveBetweenHeaderAndDataLookups()
    {
        var app = this.StartApp();
        var page = new TablePage(app).AcceptCookies<TablePage>().SwitchToContentFrame<TablePage>();
        var table = new CollectAfterReadingHeadersTable(page.FindElement(By.TagName("table")));

        table.GetColumnDataByHeader("Company").First().ShouldBe("Alfreds Futterkiste");
    }

    private sealed class CollectAfterReadingHeadersTable(WebElement element) : Table(element)
    {
        public override IEnumerable<string> Headers
        {
            get
            {
                var headers = base.Headers.ToArray();
                GC.Collect();
                return headers;
            }
        }
    }
}