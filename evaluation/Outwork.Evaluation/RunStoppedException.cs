namespace Outwork.Evaluation;

// The run cannot go on (used-up daily quota, bad key, wrong model). The current request is not recorded,
// because the failure says nothing about the model; the run continues from it later.
public class RunStoppedException(string message, Exception? innerException = null) : Exception(message, innerException);
