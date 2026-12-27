using System.Diagnostics;
using Dalamud.Game.Command;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace ffxiv_dresser_analyze_client
{
    public sealed class Plugin : IDalamudPlugin
    {
        private const string CommandName = "/dresser";

        private readonly ICommandManager commandManager;
        private readonly IDataManager dataManager;
        private readonly IChatGui chatGui;
        private readonly IPluginLog log;
        private readonly IFramework framework;
        private readonly object stateGate = new();

        private bool disposed;
        private int initializing;
        private DresserData? dresserData;
        private StaticData? staticData;
        private WebServer? webServer;

        public Plugin(ICommandManager commandManager, IDataManager dataManager, IChatGui chatGui, IPluginLog log, IFramework framework)
        {
            this.commandManager = commandManager;
            this.dataManager = dataManager;
            this.chatGui = chatGui;
            this.log = log;
            this.framework = framework;

            commandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
            {
                HelpMessage = "打开投影台整理助手本地网页（输入命令后才会启动服务并打开浏览器）。",
                ShowInHelp = true,
            });
        }

        private void OnCommand(string command, string args)
        {
            WebServer? current;
            lock (stateGate)
            {
                if (disposed) return;
                current = webServer;
            }

            if (current != null)
            {
                OpenBrowser(current.BaseUrl);
                return;
            }

            if (Interlocked.CompareExchange(ref initializing, 1, 0) != 0)
            {
                Notify("投影台整理助手正在加载，请稍候……");
                return;
            }

            _ = Task.Run(InitializeAsync);
        }

        private async Task InitializeAsync()
        {
            lock (stateGate)
            {
                if (disposed) return;
            }

            DresserData? data = null;
            WebServer? server = null;
            try
            {
                Notify("正在加载投影台整理助手，请稍候……");
                data = new DresserData(Process.GetCurrentProcess());
                var preparedStaticData = new StaticData(dataManager, log);
                server = new WebServer(preparedStaticData, data);
                server.Start();

                var url = server.BaseUrl;
                bool wasDisposed;
                lock (stateGate)
                {
                    wasDisposed = disposed;
                    if (!wasDisposed)
                    {
                        dresserData = data;
                        staticData = preparedStaticData;
                        webServer = server;
                    }
                }

                if (wasDisposed)
                {
                    server.Dispose();
                    data.Dispose();
                    return;
                }

                // 所有权已转交给插件字段。
                data = null;
                server = null;

                log.Info($"投影台整理助手已启动：{url}");
                Notify($"投影台整理助手已就绪：{url}");
                OpenBrowser(url);
            }
            catch (Exception ex)
            {
                server?.Dispose();
                data?.Dispose();
                log.Error(ex, "投影台整理助手初始化失败");
                NotifyError($"投影台整理助手初始化失败：{ex.Message}");
            }
            finally
            {
                Interlocked.Exchange(ref initializing, 0);
            }
        }

        private void OpenBrowser(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                log.Warning(ex, "无法自动打开浏览器");
                NotifyError($"无法自动打开浏览器，请手动访问：{url}");
            }
        }

        private void Notify(string message)
        {
            void Print()
            {
                try { chatGui.Print(message, null, null); }
                catch (Exception ex) { log.Warning(ex, "无法向聊天框输出信息"); }
            }

            if (framework.IsInFrameworkUpdateThread)
            {
                Print();
                return;
            }

            try
            {
                _ = framework.RunOnFrameworkThread(Print);
            }
            catch (Exception ex)
            {
                log.Warning(ex, "无法调度聊天框提示");
            }
        }

        private void NotifyError(string message)
        {
            void Print()
            {
                try { chatGui.PrintError(message, null, null); }
                catch (Exception ex) { log.Warning(ex, "无法向聊天框输出错误信息"); }
            }

            if (framework.IsInFrameworkUpdateThread)
            {
                Print();
                return;
            }

            try
            {
                _ = framework.RunOnFrameworkThread(Print);
            }
            catch (Exception ex)
            {
                log.Warning(ex, "无法调度聊天框错误提示");
            }
        }

        public void Dispose()
        {
            WebServer? server;
            DresserData? data;
            lock (stateGate)
            {
                if (disposed) return;
                disposed = true;
                server = webServer;
                data = dresserData;
                webServer = null;
                dresserData = null;
                staticData = null;
            }

            try { commandManager.RemoveHandler(CommandName); } catch { }
            server?.Dispose();
            data?.Dispose();
        }
    }
}
