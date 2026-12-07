using System.Globalization;
using IEToolkit.Core.Text;

namespace IEToolkit.Tests.Text;

public class NumberListTests
{
    private static string Read(string text) => string.Join(" | ", NumberList.Parse(text).Select(v => v.ToString(CultureInfo.InvariantCulture)));

    [Fact]
    public void Accepts_dot_and_comma_decimals()
    {
        Assert.Equal("12.5 | 13.25", Read("12.5 13,25"));
    }

    [Fact]
    public void Comma_with_a_space_separates_values()
    {
        Assert.Equal("1 | 2 | 3", Read("1, 2, 3"));
        Assert.Equal("1 | 2", Read("1 ,2"));
    }

    [Fact]
    public void Excel_column_with_turkish_decimals_works()
    {
        Assert.Equal("112,5 | 118 | 132,75".Replace(',', '.'), Read("112,5\r\n118\r\n132,75\r\n"));
    }

    [Fact]
    public void Semicolons_tabs_and_negative_numbers_work()
    {
        Assert.Equal("-1.5 | 2 | 3", Read("-1,5;2\t3"));
    }

    [Fact]
    public void Ambiguous_input_is_rejected_not_guessed()
    {
        Assert.Throws<ArgumentException>(() => NumberList.Parse("1,2,3"));
        Assert.Throws<ArgumentException>(() => NumberList.Parse("1.234,5"));
        Assert.Throws<ArgumentException>(() => NumberList.Parse("1.000.000"));
    }

    [Fact]
    public void Text_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => NumberList.Parse("10 abc 12"));
    }

    [Fact]
    public void Empty_input_gives_an_empty_list()
    {
        Assert.Equal(0, NumberList.Parse("  \n ").Count);
        Assert.Equal(0, NumberList.Parse(null).Count);
    }
}
