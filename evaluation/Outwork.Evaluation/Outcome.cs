namespace Outwork.Evaluation;

// What happened to one request (thesis, Appendix F.5). A plan emptied by the safety filter stays Usable here,
// because RQ1 is measured before the filter; it is marked by RequestResult.RejectedByFilter.
public enum Outcome
{
    Usable,
    InvalidJson,
    TypeMismatch,
    OtherStructure,
    Empty,
    Blocked,
    NoAnswer
}
