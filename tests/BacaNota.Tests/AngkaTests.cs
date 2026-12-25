public class AngkaTests
{
    [Theory]
    [InlineData("12.000", 12000)]
    [InlineData("12,000", 12000)]
    [InlineData("Rp 12.000", 12000)]
    [InlineData("Rp. 91,000", 91000)]
    [InlineData("Rp91,000", 91000)]
    [InlineData("12.500,00", 12500)]
    [InlineData("12,500.00", 12500)]
    [InlineData("1.250.000", 1250000)]
    [InlineData("1.250.000,-", 1250000)]
    [InlineData("@11000", 11000)]
    [InlineData("500", 500)]
    [InlineData("0", 0)]
    [InlineData("-5.000", -5000)]
    [InlineData("(5.000)", -5000)]
    [InlineData("12. 000", 12000)]
    [InlineData("1O.0OO", 10000)]
    [InlineData("l2.5OO", 12500)]
    [InlineData("48982.68", 48983)]
    [InlineData("12.500,49", 12500)]
    public void Rupiah_dibaca(string teks, long harap)
    {
        Assert.True(Angka.CobaRupiah(teks, out var nilai));
        Assert.Equal(harap, nilai);
    }

    [Theory]
    [InlineData("")]
    [InlineData("SOTO")]
    [InlineData("12.0000")]
    [InlineData("12/05/2026")]
    [InlineData("14:30")]
    public void Bukan_rupiah_ditolak(string teks) => Assert.False(Angka.CobaRupiah(teks, out _));

    [Theory]
    [InlineData("2", "2")]
    [InlineData("0,5", "0.5")]
    [InlineData("1.25", "1.25")]
    [InlineData("1.00", "1")]
    [InlineData("1/2", "0.5")]
    [InlineData("1,250", "1.25")]
    public void Jumlah_dibaca(string teks, string harap)
    {
        Assert.True(Angka.CobaJumlah(teks, out var nilai));
        Assert.Equal(decimal.Parse(harap, System.Globalization.CultureInfo.InvariantCulture), nilai);
    }

    [Fact]
    public void Rupiah_ditampilkan_dengan_titik_ribuan() => Assert.Equal("1.250.000", Angka.Rupiah(1250000));
}
