using Uccs.Net;
using Uccs.Nexus;

namespace Uccs.Nexus.Windows;

public partial class SessionsPage : Page
{
	public SessionsPage()
	{
		InitializeComponent();
	}

	public SessionsPage(Nexus nexus) : base(nexus)
	{
		InitializeComponent();

		Revoke.Enabled = false;
	}

	public override void Open(bool first)
	{
		Program.NexusWindows.BindWallets(this, Nexus.Vault, Wallets, Keys, null);

		if(Keys.Items.Count > 0)
		{
			Keys_SelectionChangeCommitted(null, null);
		}
	}

	protected void BindSessions()
	{
		Sessions.Items.Clear();

		var w = Wallets.SelectedItem as Wallet;
		var k = Keys.SelectedItem as WalletKey;

		foreach(var i in w.Authentications.Where(i => k == null || i.Key == k.Public))
		{
			var li = new ListViewItem(i.Key.ToString());

			li.SubItems.Add(i.Application);
			li.SubItems.Add(i.Net);
			li.SubItems.Add(i.Session.ToHex());
			li.Tag = i;

			Sessions.Items.Add(li);
		}

		Revoke.Enabled = false;
	}

	private void Keys_SelectionChangeCommitted(object sender, EventArgs e)
	{
		BindSessions();
	}

	private void Revoke_Click(object sender, EventArgs e)
	{
		WalletKey a;

		lock(Nexus.Vault)
		{
			var w = Nexus.Vault.Wallets.Find(i => i.Name == Wallets.SelectedItem as string);

			w.RemoveAuthentication(Sessions.SelectedItems[0].Tag as Authentication);

			BindSessions();
		}
	}

	private void Sessions_ItemSelectionChanged(object sender, ListViewItemSelectionChangedEventArgs e)
	{
		Revoke.Enabled = e.IsSelected;
	}
}