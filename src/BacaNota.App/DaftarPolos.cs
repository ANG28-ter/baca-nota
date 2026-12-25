using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace BacaNota.App;

/// <summary>
/// ItemsControl yang barisnya selalu terbaca pembaca layar. Bawaan WPF menyimpan elemen per item berdasarkan
/// kesamaan nilai, jadi baris (record) yang isinya sama hilang dari pembaca layar setelah daftar dimuat ulang.
/// </summary>
public sealed class DaftarPolos : ItemsControl
{
    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);
}
