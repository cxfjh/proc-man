using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Collections.Concurrent;

namespace ProcMan;

[SupportedOSPlatform("windows")]
public static partial class ProcMan {
	// 权限常量
	private const uint ThreadAccess     = 0x0002;
	private const uint ProcessAllAccess = 0x1F0FFF;

	// 线程安全的字典，记录已暂停的进程
	private static readonly ConcurrentDictionary<uint, string> Suspended = new();

	// Win32 API
	[LibraryImport("kernel32.dll", SetLastError = true)]
	private static partial nint OpenThread(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint id);

	[LibraryImport("kernel32.dll", SetLastError = true)]
	private static partial void SuspendThread(nint handle);

	[LibraryImport("kernel32.dll", SetLastError = true)]
	private static partial void ResumeThread(nint handle);

	[LibraryImport("kernel32.dll", SetLastError = true)]
	private static partial void CloseHandle(nint handle);

	[LibraryImport("kernel32.dll", SetLastError = true)]
	private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint id);

	[LibraryImport("psapi.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool EmptyWorkingSet(nint handle);

	/// <summary>列出所有进程名</summary>
	private static void List() {
		try {
			// 获取所有进程 → 提取进程名 → 过滤空值 → 去重 → 排序 → 转为列表
			var names = Process.GetProcesses().Select(p => p.ProcessName).Where(n => !string.IsNullOrEmpty(n)).Distinct().OrderBy(n => n).ToList();
			Console.WriteLine("\n================== 进程列表 ==================");

			// 显示进程列表，标记已暂停的进程
			foreach (var name in names) {
				var isSuspended = Suspended.Values.Any(n => n.Equals(name, StringComparison.OrdinalIgnoreCase)); // 检查是否有任何同名进程被暂停
				Console.WriteLine($"{name}{(isSuspended ? " [暂停]" : "")}");
			}
		} catch (Exception ex) {
			Console.WriteLine($"错误: {ex.Message}");
		}
	}

	/// <summary>暂停指定进程的所有线程</summary>
	private static void Pause(string name) {
		// 获取所有指定名称的进程
		var processes = Process.GetProcessesByName(name);
		if (processes.Length == 0) return;

		// 遍历进程的所有线程并逐个挂起
		foreach (var p in processes) {
			try {
				foreach (ProcessThread t in p.Threads) {
					var handle = OpenThread(ThreadAccess, false, (uint)t.Id);
					if (handle == 0) continue; // 无法打开线程
					SuspendThread(handle);     // 挂起线程
					CloseHandle(handle);       // 立即关闭句柄，避免泄漏
				}

				// 记录已暂停的进程，用于恢复和状态显示
				Suspended.TryAdd((uint)p.Id, p.ProcessName);
				Console.WriteLine($"已暂停: {p.ProcessName} (PID: {p.Id})");

				// 暂停后自动清理内存，释放被挂起进程的物理内存页
				CleanMemory(p);
			} catch (Exception ex) {
				Console.WriteLine($"暂停失败 (PID: {p.Id}): {ex.Message}");
			}
		}
	}

	/// <summary>恢复指定进程的所有线程</summary>
	private static void Resume(string name) {
		var processes = Process.GetProcessesByName(name);
		if (processes.Length == 0) return;

		foreach (var p in processes) {
			try {
				// 恢复所有线程
				foreach (ProcessThread t in p.Threads) {
					var handle = OpenThread(ThreadAccess, false, (uint)t.Id);
					if (handle == 0) continue;
					ResumeThread(handle); // 恢复线程（挂起计数-1）
					CloseHandle(handle);
				}

				// 从暂停记录中移除
				Suspended.TryRemove((uint)p.Id, out _);
				Console.WriteLine($"已恢复: {p.ProcessName} (PID: {p.Id})");
			} catch (Exception ex) {
				Console.WriteLine($"恢复失败 (PID: {p.Id}): {ex.Message}");
			}
		}
	}

	/// <summary>清理进程内存（工作集）</summary>
	private static void CleanMemory(Process process) {
		// 打开进程句柄
		var handle = OpenProcess(ProcessAllAccess, false, (uint)process.Id);
		if (handle == 0) return;

		try {
			// 清空工作集
			if (EmptyWorkingSet(handle)) {
				process.Refresh(); // 刷新进程信息，获取最新的内存使用情况
				Console.WriteLine($"内存已清理 (PID: {process.Id})");
			} else Console.WriteLine($"清理失败，错误码: {Marshal.GetLastWin32Error()}");
		} finally {
			CloseHandle(handle); // 确保句柄被关闭，防止资源泄漏
		}
	}

	/// <summary>运行主程序</summary>
	private static void Run() {
		while (true) {
			Console.WriteLine("\n请选择操作:");
			Console.WriteLine("1.列出进程");
			Console.WriteLine("2.暂停进程");
			Console.WriteLine("3.恢复进程");
			Console.Write("\n请输入 (1-3): ");

			var input = Console.ReadLine()?.Trim();
			switch (input) {
				case "1": List(); break;
				case "2":
					Console.Write("请输入进程名: ");
					var pauseName = Console.ReadLine()?.Trim();
					if (!string.IsNullOrEmpty(pauseName)) Pause(pauseName);
					break;
				case "3":
					Console.Write("请输入进程名: ");
					var resumeName = Console.ReadLine()?.Trim();
					if (!string.IsNullOrEmpty(resumeName)) Resume(resumeName);
					break;
				default:
					Console.Clear(); // 无效输入时清屏
					break;
			}
		}
		// ReSharper disable once FunctionNeverReturns
	}

	public static void Main() => Run();
}