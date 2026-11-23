using IrisScript.Kernel.Diagnostics;

// Each test writes below its own temp directory and builds its own compiler, and the library holds no mutable static state,
// so any two tests may run at once.
[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace IrisScript.Tests.Support;

/// <summary>Holds the cleanup of the test assembly, which removes the temp root that its tests write under.</summary>
[TestClass]
public sealed class TestAssembly
{
	/// <summary>Holds every diagnostic that any sink of the run records to the frozen code of its message.</summary>
	[AssemblyInitialize]
	public static void ObserveDiagnostics(TestContext _) => DiagnosticSink.Observer = diagnostic => DiagnosticCodeNet.Record([diagnostic]);

	/// <summary>
	/// Fails the run when a diagnostic of any test produced a diagnostic whose code differs from the frozen code of its message, then
	/// removes this run's temp root after all its tests have run.
	/// </summary>
	[AssemblyCleanup]
	public static void RemoveTempRoot()
	{
		string[] mismatches = DiagnosticCodeNet.Mismatches();

		try
		{
			if (Directory.Exists(TestWorkspace.TempRoot))
				Directory.Delete(TestWorkspace.TempRoot, true);
		}
		catch (IOException) { }
		catch (UnauthorizedAccessException) { }

		Assert.IsEmpty(mismatches, "Frozen code net: these diagnostics carry another code than the frozen table gives their message:\n" + string.Join("\n", mismatches));
	}
}
