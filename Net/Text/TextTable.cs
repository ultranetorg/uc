namespace Uccs.Net;

public abstract class TextTable<E> : Table<StringId, E> where E : class, ITableEntry<StringId>
{
	public TextTable(Mcv mcv, string name, bool index) : base(mcv, name, index)
	{
	}
 }

public class TextExecution<E, T> : TableExecution<StringId, E, T> where E : class, ITableEntry<StringId> where T : TextTable<E>
{
	public TextExecution(T table, Execution execution) : base(table, execution)
	{
	}
}