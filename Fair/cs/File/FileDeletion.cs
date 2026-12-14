namespace Uccs.Fair;

public class FileDeletion : FairOperation
{
	public AutoId File { get; set; }

	public override bool IsValid(McvNet net) => true;
	public override string Explanation => $"File={File}";

	public FileDeletion()
	{
	}

	public override void Read(Reader reader)
	{
		File = reader.Read<AutoId>();
	}

	public override void Write(Writer writer)
	{
		writer.Write(File);
	}

	public override void Execute(FairExecution execution)
	{
		if(!FileExists(execution, File, out var f, ref Error))
			return;

		if(f.Refs > 0)
		{
			Error = NotEmptyReferencies;
			return;
		}

		switch((FairTable)f.Owner.Table)
		{
			case FairTable.Author:
			{
				if(!CanAccessAuthor(execution, f.Owner.Id as AutoId, out var o, ref Error))
					return;

				o = execution.Authors.Affect(o.Id);
				o.Files = o.Files.Remove(f.Id);
				execution.Free(o, o, execution.Net.EntityLength + f.Data.Length);
				break;
			}
			case FairTable.Store:
			{
				if(!IsModerator(execution, f.Owner.Id as AutoId, out var o, ref Error))
					return;

				o = execution.Stores.Affect(o.Id);
				o.Files = o.Files.Remove(f.Id);
				execution.Free(o, o, execution.Net.EntityLength + f.Data.Length);
				break;
			}
			default:
			{
				Error = InvalidOwnerAddress;
				return;
			}
		}

		f = execution.Files.Affect(f.Id);
		f.Deleted = true;

	}
}