#if UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
	/// <summary>
	/// Moves of legacy variable links into VariableReferences that are waiting to happen.
	/// They can't be done during deserialization, since the variables they point at may not
	/// be loaded yet. They run on the next editor tick, or sooner for whatever can't wait
	/// that long (see <see cref="Flush"/>).
	/// </summary>
	internal static class LegacyLinkQueue
	{
		// Unity may deserialize off the main thread
		private static readonly ConcurrentQueue<Func<bool>> _pending =
			new ConcurrentQueue<Func<bool>>();

		// Moves that couldn't be done yet, since their variables have no ID until Hyphration
		// gives them one. Each is let go once done, or once what it's about is destroyed.
		private static readonly List<Func<bool>> _waiting = new List<Func<bool>>();

		/// <summary>
		/// <paramref name="tryMove"/> says whether the move is done. If not, it's tried again
		/// on every later flush.
		/// </summary>
		public static void Enqueue(Func<bool> tryMove)
		{
			_pending.Enqueue(tryMove);
			EditorApplication.delayCall += FlushAndLog;
		}

		private static void FlushAndLog()
		{
			List<Exception> failures = Flush();
			foreach (Exception failure in failures)
			{
				Debug.LogException(failure);
			}
		}

		/// <summary>
		/// Tries every waiting move now. One failing doesn't stop the rest.
		/// </summary>
		public static List<Exception> Flush()
		{
			var failures = new List<Exception>();
			var toTry = new List<Func<bool>>(_waiting);
			_waiting.Clear();
			while (_pending.TryDequeue(out Func<bool> tryMove))
			{
				toTry.Add(tryMove);
			}

			foreach (Func<bool> tryMove in toTry)
			{
				try
				{
					if (!tryMove())
					{
						_waiting.Add(tryMove);
					}
				}
				catch (Exception e)
				{
					failures.Add(e);
				}
			}

			return failures;
		}
	}
}
#endif
