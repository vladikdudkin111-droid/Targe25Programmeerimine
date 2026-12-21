using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using Xunit;

namespace TARge25Shop.KindergartenTest;

public class KindergartenUiTests : IDisposable
{
    private const string ListUrl = "http://localhost:5277/Kindergarten";
    private readonly ChromeDriver _browser = new();

    /// <summary>
    /// Loob rühma, kontrollib selle andmeid ja muudab nime.
    /// ID peab jääma samaks ja pärast kustutamist peab rühm nimekirjast kaduma.
    /// </summary>
    [Fact]
    public void DeleteRemovesGroupAfterUpdate()
    {
        string name = "Päikesekiired";
        string updatedName = "Päikesekiired 2";

        _browser.Navigate().GoToUrl(ListUrl);
        Assert.Null(FindRow(name));
        Assert.Null(FindRow(updatedName));

        CreateGroup(name);
        OpenGroupPage(name, "Details");

        string id = DetailsValue("Id");

        Assert.NotEqual(Guid.Empty, Guid.Parse(id));
        Assert.Equal(name, DetailsValue("Group name"));
        Assert.Equal("12", DetailsValue("Children count"));
        Assert.Equal("Metsatark", DetailsValue("Kindergarten name"));
        Assert.Equal("Mari", DetailsValue("Teacher name"));

        ClickLink("Update");
        Fill("GroupName", updatedName);
        SubmitForm();

        Assert.Null(FindRow(name));
        AssertRow(updatedName, "12", "Metsatark", "Mari");

        OpenGroupPage(updatedName, "Delete");
        Assert.Equal(id, DetailsValue("Id"));
        Assert.Equal(updatedName, DetailsValue("Group name"));
        SubmitForm();

        _browser.Navigate().Refresh();

        Assert.True(_browser.FindElement(
            By.CssSelector("main table")).Displayed);

        Assert.Null(FindRow(updatedName));

        Assert.Empty(_browser.FindElements(
            By.CssSelector($"main tbody a[href$='/{id}']")));
    }

    /// <summary>
    /// Kontrollib, et rühma karu 1 detailvaates kuvatakse õpetaja mari
    /// kuigi nimekirjas on ka rühm karu 10 õpetajaga kati
    /// </summary>
    [Fact]
    public void SimilarNamesOpenCorrectGroup()
    {
        _browser.Navigate().GoToUrl(ListUrl);

        Assert.Null(FindRow("Karu 1"));
        Assert.Null(FindRow("Karu 10"));

        CreateGroup("Karu 10", "Kati");
        CreateGroup("Karu 1", "Mari");

        try
        {
            AssertRow("Karu 10", "12", "Metsatark", "Kati");
            AssertRow("Karu 1", "12", "Metsatark", "Mari");

            OpenGroupPage("Karu 1", "Details");

            Assert.Equal("Karu 1", DetailsValue("Group name"));
            Assert.Equal("Mari", DetailsValue("Teacher name"));
        }
        finally
        {
            _browser.Navigate().GoToUrl(ListUrl);
            DeleteGroup("Karu 1", "Mari");
            DeleteGroup("Karu 10", "Kati");
        }
    }

    private string DetailsValue(string label) =>
        _browser.FindElement(By.XPath(
            $"//main//dt[normalize-space(.)='{label}']/following-sibling::dd[1]")).Text;

    private void OpenCreateForm()
    {
        _browser.Navigate().GoToUrl(ListUrl);
        ClickLink("Create");
    }

    private void CreateGroup(string name, string teacher = "Mari")
    {
        OpenCreateForm();
        FillForm(name, "12", "Metsatark", teacher);
        SubmitForm();
        var tables = _browser.FindElements(By.CssSelector("main table"));
        var errors = _browser.FindElements(
                By.CssSelector("main .field-validation-error, main .validation-summary-errors"))
            .Select(element => element.Text)
            .Where(message => !string.IsNullOrWhiteSpace(message));

        Assert.True(
            tables.Count > 0,
            $"Pärast salvestamist ei avanenud rühmade nimekiri. URL: {_browser.Url}. " +
            $"Vormi vead: {string.Join(" | ", errors)}");
    }

    private void FillForm(string name, string count, string kindergarten, string teacher)
    {
        Fill("GroupName", name);
        Fill("ChildrenCount", count);
        Fill("KindergartenName", kindergarten);
        Fill("TeacherName", teacher);
    }

    private void Fill(string fieldName, string value)
    {
        var input = Field(fieldName);
        input.Clear();

        if (value.Length > 0)
        {
            input.SendKeys(value);
        }
    }

    private IWebElement Field(string name) =>
        _browser.FindElement(By.Name(name));

    private void ClickLink(string text) =>
        _browser.FindElement(By.LinkText(text)).Click();

    private void SubmitForm() =>
        _browser.FindElement(By.CssSelector("main form button[type='submit']")).Click();

    private IWebElement? FindRow(string name, string? teacher = null)
    {
        return _browser.FindElements(By.CssSelector("main table tbody tr"))
            .SingleOrDefault(row =>
            {
                var cells = row.FindElements(By.TagName("td"));
                return cells[1].Text == name &&
                    (teacher == null || cells[4].Text == teacher);
            });
    }

    private void AssertRow(string name, string count, string kindergarten, string teacher)
    {
        var row = FindRow(name, teacher);
        Assert.NotNull(row);

        var cells = row.FindElements(By.TagName("td"));
        Assert.Equal(name, cells[1].Text);
        Assert.Equal(count, cells[2].Text);
        Assert.Equal(kindergarten, cells[3].Text);
        Assert.Equal(teacher, cells[4].Text);
    }

    private void OpenGroupPage(string name, string link, string? teacher = null)
    {
        var row = FindRow(name, teacher);
        Assert.NotNull(row);
        row.FindElement(By.LinkText(link)).Click();
    }

    private void DeleteGroup(string name, string? teacher = null)
    {
        OpenGroupPage(name, "Delete", teacher);
        SubmitForm();
    }

    public void Dispose() => _browser.Dispose();
}