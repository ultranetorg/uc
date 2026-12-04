using System;
using System.Net;
using System.Collections.Generic;
using System.Threading;

using Uccs.Net;
using Uccs.Nexus;
using System.IO;
using Uccs.Rdn;

namespace TestAutomation;

public class Os
{
	public delegate void Delegate(Os d);

	public string Name;
	public string Profile;
	public IPAddress IP;

	public Nexus Nexus;
	public List<McvNode> Nodes = [];
	public NodeDelegate NodeStarted;

	public Delegate Stopped;

	public McvNode FindNode(string netName) => Nodes.Find(i => i.Net.Name == netName);
	public T FindNode<T>() where T : McvNode => Nodes.Find(i => i is T) as T;
	public Dictionary<McvNode, McvCli> Clis = [];

	public Os(string name)
	{
		Name = name;
	}

	public void CreateSession(string username)
	{
		lock(Nodes[0].Peering.Lock)
			Nodes[0].Peering.CreateSession(Name, username, null);
	}

	public override string ToString()
	{
		return Name;
	}

	public string GetProfileDirPath(TestBase test)
	{
		return Path.Combine(TaEnvironment.Tmp, test.GetType().Name, Name);
	}

	//public LocalResource GetLocalResourceByUra(string ura)
	//{
	//	return FindNode<RdnNode>().ResourceHub.Find(Ura.Parse(ura));
	//}

	//public LocalResource GetLocalResourceByUra(Ura ura)
	//{
	//	return FindNode<RdnNode>().ResourceHub.Find(ura);
	//}

	public LocalRelease GetLocalResourceByUrn(string urn)
	{
		return FindNode<RdnNode>().ResourceHub.Find(Urn.Parse(urn));
	}

	public LocalRelease GetLocalResourceByUrn(Urn urn)
	{
		return FindNode<RdnNode>().ResourceHub.Find(urn);
	}

	/// <summary> How long one node or Nexus may take to stop before we give up on it. </summary>
	public static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(30);

	/// <summary>
	/// Stops all nodes and the Nexus. Keeps going if one of them fails or hangs and throws the collected errors at the end.
	/// A node that aborted itself hangs in Stop() (its thread joins itself), so every Stop() runs with <see cref="StopTimeout"/>.
	/// </summary>
	public void Stop()
	{
		List<Exception> errors = [];

		foreach(var j in Nodes)
			StopWithTimeout($"node {j.GetType().Name}", j.Stop, errors);

		if(Nexus != null && !StopWithTimeout("Nexus", Nexus.Stop, errors))
		{
			// Nexus.Stop() stops its API server and then hangs in RdnNode.Stop(). Stop what comes after that ourselves.
			StopWithTimeout("Nexus ICCP peering", () => Nexus.IccpPeering?.Stop(), errors);
			StopWithTimeout("Nexus vault", Nexus.Vault.Stop, errors);
		}

		Stopped?.Invoke(this);

		if(errors.Count > 0)
			throw new AggregateException($"Failed to stop {Name}.", errors);
	}

	/// <summary>
	/// Runs a Stop() on a background thread, so a hung one cannot keep the process alive.
	/// Returns false and records an error if it failed or did not end within <see cref="StopTimeout"/>.
	/// </summary>
	bool StopWithTimeout(string what, Action stop, List<Exception> errors)
	{
		Exception error = null;

		var t = new Thread(() =>
		{
			try { stop(); }
			catch(Exception e) { error = e; }
		})
		{
			IsBackground = true,
			Name = $"Stop {Name} {what}"
		};

		t.Start();

		if(!t.Join(StopTimeout))
		{
			errors.Add(new TimeoutException($"{Name}: {what} did not stop within {StopTimeout.TotalSeconds} seconds. It is left running in the background."));
			return false;
		}

		if(error != null)
		{
			errors.Add(error);
			return false;
		}

		return true;
	}
}