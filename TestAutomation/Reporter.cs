using System;
using System.Xml;
using System.Diagnostics;
using System.Collections.Generic;

using CommonUtils;
using CommonUtils.Ext;
using System.Text;

namespace JunitReporter;

public static class Reporter
{
	static List<TestSuiteRecord> TestSuites = [];
	static TestSuiteRecord CurrentTestSuite;
	static TestRecord? CurrentTest;
	class TestSuiteRecord
	{
		public string Name = string.Empty;
		public DateTime Timestamp;
		public List<TestRecord> Tests = [];
	}
	class TestRecord
	{
		public string Name = string.Empty;
		public string ClassName = string.Empty;
		public string Description = string.Empty;
		public TimeSpan ExecutionTime;
		public string? FailMessage;
		public Exception? Exception;

		public string SystemOut = "";
		public string SystemErr = "";
	}

	public static Action? OnEndTest = null;
	public static bool LogToConsole = true;

	static readonly Stopwatch time = new();

	/// <summary> How many tests this run is going to execute. Set before the first test, used by the progress line. </summary>
	public static int TotalTests;
	static readonly Stopwatch runTime = new();

	static XmlWriter? w = null;
	static XmlWriterSettings settings = new XmlWriterSettings
	{
		Indent = true,              // Enable indentation
		NewLineOnAttributes = false, // New line for attributes
		OmitXmlDeclaration = false  // Include XML declaration
	};

	public static void BeginSuite(string suitName)
	{
		CurrentTestSuite = new TestSuiteRecord() { Name = suitName, Timestamp = DateTime.Now };
		TestSuites.Add(CurrentTestSuite);
	}

	public static void BeginTest(string name, string className, string desc)
	{
		if (CurrentTestSuite == null) throw new Exception("BeginTest() should be called only after BeginTestSuite() because a test is a part of a test suite.");

		CurrentTest = new() { Name = name, ClassName = className, Description = desc };
		CurrentTestSuite.Tests.Add(CurrentTest);

		time.Reset();
		time.Start();

		if (!runTime.IsRunning)
		{
			runTime.Start();
			SetTitle($"0/{TotalTests} tests");
		}

		Console.ForegroundColor = ConsoleColor.Blue;
		Console.WriteLine($"Starting test class: {CurrentTest.ClassName}; Test name: {CurrentTest.Name}");
		Console.ResetColor();

	}

	public static void Report(Exception? e = null, string ? failMsg = null)
	{
		if (CurrentTest == null) throw new Exception("Report() should be called only after BeginTest() because report is being done on the current test.");

		CurrentTest.ExecutionTime = time.Elapsed;
		CurrentTest.Exception = e;
		CurrentTest.FailMessage = failMsg;

		// The result and the progress of the run in one line; a failed test also gets its message and stack.
		ReportProgress();

		if (CurrentTest.Exception != null)
			ConsoleWriteLineColored($"Message: \"{CurrentTest.FailMessage}\"; Stack:{CurrentTest.Exception.GetFullStack()}", ConsoleColor.Red);
	}

	public static void Message(StandardOutputStreamType type, string msg, ConsoleColor? color = null)
	{
		if (CurrentTest == null) throw new Exception("You can call 'Message()' only after 'BeginTest()'.");

		if (type == StandardOutputStreamType.Out) CurrentTest.SystemOut += msg + "\n";
		if (type == StandardOutputStreamType.Err) CurrentTest.SystemErr += msg + "\n";

		Console.ForegroundColor = color ?? (type == StandardOutputStreamType.Out ? ConsoleColor.Cyan : ConsoleColor.Red);
		Console.WriteLine(msg);
		Console.ResetColor();
	}

	static public void Write(string filePath)
	{
		w = XmlWriter.Create(filePath, settings);
		w.WriteStartDocument();
		w.WriteStartElement("testsuites");

		foreach (TestSuiteRecord ts in TestSuites)
		{
			w.WriteStartElement("testsuite");
			w.WriteAttributeString("name", ts.Name);
			w.WriteAttributeString("timestamp", DateTime.Now.ToString());

			foreach (TestRecord tr in ts.Tests)
			{
				w.WriteStartElement("testcase");
				w.WriteAttributeString("name", tr.Name);
				w.WriteAttributeString("className", tr.ClassName);
				w.WriteAttributeString("time", tr.ExecutionTime.TotalSeconds.ToString() + "s");

				Console.Write($"{tr.ClassName} ");

				if (tr.Description != string.Empty)
				{
					w.WriteAttributeString("description", tr.Description);
					// w.WriteStartElement("property");
					// w.WriteAttributeString("name", "description");
					// w.WriteString(tr.Description);
					// w.WriteEndElement(); // Close "property"
				}

				if (!string.IsNullOrEmpty(tr?.SystemOut))
					w.WriteElementString("system-out", tr.SystemOut.PrepXml());
				if (!string.IsNullOrEmpty(tr?.SystemErr))
					w.WriteElementString("system-err", tr.SystemErr.PrepXml());

				if (tr?.Exception != null)
				{
					w.WriteStartElement("failure");
					if (tr.FailMessage != null) w.WriteAttributeString("message", tr.FailMessage);
					w.WriteString(tr.Exception.GetFullStack());
					w.WriteEndElement(); // Close "failure"
					Console.ForegroundColor = ConsoleColor.DarkRed;
					ConsoleWriteLineColored("FAILED", ConsoleColor.Red);
				} else ConsoleWriteLineColored("PASSED", ConsoleColor.Green);

				w.WriteEndElement(); // Close "testcase"
			}

			w.WriteEndElement(); // Close "testsuite"
		}

		w.WriteEndElement(); // Close "testsuites"
		w.WriteEndDocument();
		w.Close();

		// Passed test counter, e.g. "PASSED: 34/60".
		(int total, int passed) = CountTests();

		ConsoleWriteLineColored($"PASSED: {passed}/{total}", passed == total ? ConsoleColor.Green : ConsoleColor.Red);
	}

	/// <summary> Tests that have started so far, and how many of them passed. Call after the current test is reported. </summary>
	static (int total, int passed) CountTests()
	{
		int total = 0, passed = 0;
		foreach (TestSuiteRecord ts in TestSuites)
			foreach (TestRecord tr in ts.Tests)
			{
				total++;
				if (tr.Exception == null) passed++;
			}

		return (total, passed);
	}

	/// <summary>
	/// Prints the progress of the run after a test, e.g. "[12/87] FeeValidation PASSED in 19s | 9 passed, 3 failed | 5m 12s elapsed",
	/// and puts the counts into the console window title.
	/// </summary>
	static void ReportProgress()
	{
		(int done, int passed) = CountTests();
		int failed = done - passed;
		int total = Math.Max(TotalTests, done);
		bool ok = CurrentTest!.Exception == null;

		ConsoleWriteLineColored($"[{done}/{total}] {CurrentTest.ClassName} {(ok ? "PASSED" : "FAILED")} in {Short(CurrentTest.ExecutionTime)} | {passed} passed, {failed} failed | {Short(runTime.Elapsed)} elapsed",
								ok ? ConsoleColor.Green : ConsoleColor.Red);

		SetTitle($"{done}/{total} tests | {passed} passed, {failed} failed | {Short(runTime.Elapsed)}");
	}

	/// <summary> "19s", "5m 12s" or "1h 02m". </summary>
	static string Short(TimeSpan t)
	{
		if (t.TotalHours >= 1) return $"{(int)t.TotalHours}h {t.Minutes:00}m";
		if (t.TotalMinutes >= 1) return $"{t.Minutes}m {t.Seconds:00}s";
		return $"{t.Seconds}s";
	}

	static void SetTitle(string title)
	{
		try
		{
			Console.Title = "TestAutomation: " + title;
		}
		catch (Exception)
		{
			// No console window to title, for example when the output is redirected on some systems.
		}
	}

	public static string ToUTF8(string s)
	{
		byte[] bytes = Encoding.Default.GetBytes(s);
		return Encoding.UTF8.GetString(bytes);
	}

	public static void ConsoleWriteLineColored(string s, ConsoleColor fg)
	{
		Console.ForegroundColor = fg;
		Console.WriteLine(s);
		Console.ResetColor();
	}

}
