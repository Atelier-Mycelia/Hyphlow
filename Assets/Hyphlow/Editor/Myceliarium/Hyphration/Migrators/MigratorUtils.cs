using System.Collections.Generic;
using UnityEditor;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	internal static class MigratorUtils
	{
		// By reference, since Muscariables compare by value
		public static int IndexOfReference(IReadOnlyList<IVariable> list, IVariable item)
		{
			for (int i = 0; i < list.Count; i++)
			{
				if (ReferenceEquals(list[i], item))
				{
					return i;
				}
			}

			return -1;
		}

		// The variables are saved on the manager component rather than the Flowchart
		public static void MarkVariablesDirty(Flowchart flowchart)
		{
			EditorUtility.SetDirty(flowchart);
			if (flowchart.TryGetComponent(out VariableManagerComponent manager))
			{
				EditorUtility.SetDirty(manager);
			}
		}
	}
}
