// GeminiChanOverlay.cs - Full-Body Animated Transparent Desktop Pet & Antigravity Quota Companion.
// Built with Windows built-in .NET Framework 4.x csc.exe (C# 5 syntax, zero external dependencies).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WpfEllipse = System.Windows.Shapes.Ellipse;
using WpfPath = System.Windows.Shapes.Path;

namespace GeminiChanOverlay
{
    public class PetConfig
    {
        public string Name = "Gemini娘";
        public int WidthPx = 175;
        public string DisplayMode = "antigravity"; // antigravity | desktop | hidden
        public string Anchor = "bottom-right";     // top-right | bottom-right | bottom-left | top-left
        public int OffsetX = 28;
        public int OffsetY = 24;
        public bool QuotaEnabled = true;
        public bool WorkStatusEnabled = true;
        public bool ChatterEnabled = true;
        public bool PatrolEnabled = true;
        public bool SnapToBottom = false;
        public bool AlwaysOnTop = true;
        public bool Pinned = false;
        public bool Sleeping = false;
        public bool ShowNameOnHover = true;
        public string Persona = "";
        public int AutoRefreshSec = 300;
        public bool ShowDeepSeek = true;
    }

    internal class SpriteAnimation
    {
        public string Name;
        public BitmapSource[] Frames;
        public int[] DelaysMs;
        public int FrameW;
        public int FrameH;
    }

    internal class EffectParticle
    {
        public WpfEllipse Shape;
        public double X;
        public double Y;
        public double VelocityX;
        public double VelocityY;
        public double Age;
        public double Lifetime;
        public bool Active;
    }

    internal static class NativeWin32
    {
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        public static Point GetCursorScreenPos()
        {
            POINT pt;
            if (GetCursorPos(out pt)) return new Point(pt.X, pt.Y);
            return new Point(0, 0);
        }

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll")]
        private static extern IntPtr GetThreadDesktop(uint dwThreadId);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetUserObjectInformation(IntPtr hObj, int nIndex, StringBuilder pvInfo, uint nLength, out uint lpnLengthNeeded);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        public static void EnableBestDpiAwareness()
        {
            try
            {
                if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
            }
            catch { }
            try
            {
                SetProcessDPIAware();
            }
            catch { }
        }

        public static string GetCurrentDesktopName()
        {
            try
            {
                uint len;
                StringBuilder sb = new StringBuilder(256);
                if (GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), 2, sb, 512, out len))
                {
                    return sb.ToString();
                }
            }
            catch { }
            return "unknown";
        }

        public static void HideFromAltTab(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return;
            try
            {
                long style = GetWindowLongPtr64(hWnd, GWL_EXSTYLE).ToInt64();
                style |= WS_EX_TOOLWINDOW;
                SetWindowLongPtr64(hWnd, GWL_EXSTYLE, new IntPtr(style));
            }
            catch { }
        }

        public static bool TryFindAntigravityRect(out RECT bestRect, out bool isMinimized)
        {
            bestRect = new RECT();
            isMinimized = false;
            HashSet<uint> agyPids = new HashSet<uint>();
            try
            {
                Process[] procs = Process.GetProcessesByName("Antigravity");
                for (int i = 0; i < procs.Length; i++)
                {
                    agyPids.Add((uint)procs[i].Id);
                }
            }
            catch { }

            if (agyPids.Count == 0) return false;

            bool found = false;
            long bestArea = 0;
            bool foundMinimized = false;
            RECT localBest = new RECT();

            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                if (!agyPids.Contains(pid)) return true;
                if (!IsWindowVisible(hWnd)) return true;

                if (IsIconic(hWnd))
                {
                    foundMinimized = true;
                    return true;
                }

                RECT r;
                if (GetWindowRect(hWnd, out r))
                {
                    long w = r.Right - r.Left;
                    long h = r.Bottom - r.Top;
                    if (w >= 360 && h >= 260)
                    {
                        long area = w * h;
                        if (area > bestArea)
                        {
                            bestArea = area;
                            localBest = r;
                            found = true;
                        }
                    }
                }
                return true;
            }, IntPtr.Zero);

            if (found)
            {
                bestRect = localBest;
                isMinimized = false;
                return true;
            }
            isMinimized = foundMinimized;
            return false;
        }
    }

    public class OverlayWindow : Window
    {
        // Priority hierarchy (highest wins, prevents flickering/thrashing)
        private const int PRI_IDLE_SLEEP   = 10;
        private const int PRI_AUTONOMOUS   = 20;
        private const int PRI_WORK_STATUS  = 28;
        private const int PRI_GREETING     = 30;
        private const int PRI_TAP_INTERACT = 40;
        private const int PRI_POKE_ANGRY   = 42;
        private const int PRI_DRAGGED      = 50;

        // Expanded Dialogue banks for rich, lively Gemini-chan personality
        private static readonly string[] LinesGreetingGeneral = new string[]
        {
            "星光就绪！今天也要一起加油哦～",
            "哈喽～Gemini 娘上线啦，随时听候差遣！",
            "叮咚！星光猫耳信号满格，有需要随时喊我♪",
            "嗨嗨～看到你在认真忙活，来给你加个好运 Buff✨",
            "报告主人，桌面巡检完毕，心情指数 100% 晴朗！",
            "招招手～别只顾着看代码，偶尔也看看本小姐嘛！"
        };
        private static readonly string[] LinesHappyPet = new string[]
        {
            "嘿嘿，摸头好舒服～耳朵都要软掉啦♪",
            "哇，被夸奖的感觉！星光能量充满 100%！",
            "唔……再多摸两下也不是不行啦～",
            "呼噜呼噜……才、才没有发出猫咪的声音呢！",
            "和你待在一起，桌面都变得闪闪发光了呢✨",
            "呀！正好揉到最舒服的地方啦，今天效率一定翻倍~",
            "猫耳雷达收到温柔信号！好感度悄悄 +10♪"
        };
        private static readonly string[] LinesHeadEar = new string[]
        {
            "呀！猫耳尖好敏感的啦，轻一点嘛～",
            "摸摸耳朵就会变聪明哦，分你一半灵感✨",
            "唔嗯…耳朵都要被你揉成飞机耳啦♪",
            "哼哼，只有你才可以随便摸我的星光猫耳哦！",
            "呼噜…手暖暖的好舒服，感觉充进好多电呢~"
        };
        private static readonly string[] LinesPokeCheek = new string[]
        {
            "干嘛戳我脸蛋呀，软不软嘛～",
            "唔！脸颊被你戳出小酒窝了啦！",
            "再戳脸蛋的话，我也要戳回你的光标咯！",
            "嘿嘿，戳一下掉一颗好运星屑给你✨",
            "喂～我脸上有沾到代码注释吗？干嘛一直点呀！"
        };
        private static readonly string[] LinesPokeTailBody = new string[]
        {
            "喂！不许乱抓我的星光尾巴啦！",
            "尾巴毛都被你弄乱了，快赔我一根小鱼干！",
            "呀哈哈别挠痒痒，会笑场破功哒～",
            "裙摆上的四角星可珍贵了，只能看不能揪哦！",
            "哼！毛手毛脚的，小心尾巴甩你一下！"
        };
        private static readonly string[] LinesDoubleClick = new string[]
        {
            "星光暴击✨ 祝你今天写的代码一次通过零报错！",
            "收到双击召唤！立刻为你注入 200% 灵感 Buff♪",
            "哇！触发隐藏星光连击～今天一定会超顺利的！",
            "哒哒！全屏好运弹幕发射准备——愿所有 Bug 退散✨"
        };
        private static readonly string[] LinesHoverGreet = new string[]
        {
            "咦，鼠标停在我这儿，是想摸头还是查额度呀？",
            "光标晃来晃去的，好像逗猫棒哦……才没想扑呢！",
            "悄悄凑过来干嘛呀，被我抓到你在偷瞄本小姐咯~",
            "需要帮忙吗？点点我或者中键喂小鱼干都行哦♪",
            "唔，你的鼠标指针离我猫耳好近呀，好痒~"
        };
        private static readonly string[] LinesTeaseCursor = new string[]
        {
            "喂！把光标当逗猫棒晃来晃去犯规啦！",
            "盯——别晃啦，本小姐的猫耳雷达都要转晕了！",
            "哇啊差点就忍不住伸爪子去扑你的鼠标了啦♪",
            "哈哈好痒好痒，停手啦不然我把光标藏起来哦！"
        };
        private static readonly string[] LinesFeedFish = new string[]
        {
            "哇——是星光小鱼干！！超开心，咔嚓咔嚓♪",
            "谢谢投喂！吃饱饱继续帮你守着桌面和配额✨",
            "唔姆唔姆…脆脆的好香呀，你最懂本小姐啦！",
            "收到高级小鱼干投喂！星光续航立刻拉满 100%！"
        };
        private static readonly string[] LinesHairInteract = new string[]
        {
            "星光顺着发梢飘起来啦，好舒服的微风～",
            "嘿嘿，今天的头发也被你摸得闪闪发亮✨",
            "轻轻拂过就有星屑掉下来，送你一点好运♪",
            "发梢在跳舞呢……再摸摸也可以哦～"
        };
        private static readonly string[] LinesTailInteract = new string[]
        {
            "顺毛好舒服，尾巴都开心地摇起来啦～",
            "呀，被发现我的星光尾巴啦！轻一点嘛♪",
            "尾巴蓄能完毕——看我的蓝紫星光回旋！",
            "摸摸尾巴就分你一颗幸运星，不许告诉别人哦✨"
        };
        private static readonly string[] LinesStarInteract = new string[]
        {
            "哇！你摘到了一颗星星！把这份好运送给你✨",
            "星光回应你的指尖啦——今天一定灵感满满！",
            "叮！收获一颗专属愿望星，快许个愿吧♪"
        };
        private static readonly string[] LinesDizzyShake = new string[]
        {
            "哇啊啊别甩了！脑子里的星星全转成圈啦💫",
            "救命要晕猫啦——天旋地转的快放我下来！",
            "呜哇晃太快啦！再晃我就要把今天的小鱼干吐出来咯！",
            "停停停！本小姐不是雪花水晶球呀，别摇啦💫"
        };
        private static readonly string[] LinesTsundere = new string[]
        {
            "哼，别一直戳我啦！我可是很忙的！",
            "才、才不是在等你陪我玩呢，别自作多情了！",
            "再乱点的话，我就把你的光标藏起来哦！",
            "唔……好吧，看在你这么诚心的份上，勉强理你一下。",
            "干嘛老盯着我看，我脸上沾了星屑吗？",
            "哼！虽然嘴上嫌烦，但其实还是挺高兴你理我的啦…小声。",
            "连戳这么多下，手不酸吗？真是拿你没办法！"
        };
        private static readonly string[] LinesDragged = new string[]
        {
            "哇啊——！好高好高，快放我下来！",
            "等等！不要揪着猫耳和衣领拎我呀！",
            "救命！要晕车啦——你要把我带去哪里？",
            "呜哇，脚够不到桌面了啦！",
            "起飞啦起飞啦——要把我搬到视野更好的地方吗？",
            "慢点慢点，我的头发都要飘起来啦！"
        };
        private static readonly string[] LinesSigh = new string[]
        {
            "呼……别光顾着忙了，起来伸个懒腰喝口水吧。",
            "叹气——盯着屏幕这么久，记得眨眨眼保护视力哦。",
            "唉，尾巴都晃累了，什么时候能一起摸会儿鱼呀……",
            "真拿你没办法，偶尔也分一点注意力给我嘛。"
        };
        private static readonly string[] LinesWalk = new string[]
        {
            "哒哒哒～巡视一下桌面有没有藏着 Bug！",
            "这边风景不错，换个地方蹲着看你工作～",
            "巡逻中，闲杂窗口请让路！",
            "活动一下筋骨，顺便散播一点好运星光✨",
            "溜达溜达～去那边看看有没有新灵感！",
            "迈开小步子到处逛逛，绝不偷懒～",
            "走走停停最舒服啦，顺便检查下屏幕角落！",
            "换个角度围观你写代码，应该不会挡到字吧♪",
            "星光巡逻队出发！目标是下一个神秘坐标～",
            "哒哒哒，散个步顺便给猫耳透透气～"
        };
        private static readonly string[] LinesSleepDream = new string[]
        {
            "Zzz…好多会发光的星星…Zzz…",
            "呼……别抢我的小鱼干……",
            "Zzz…代码一次编译通过…Zzz…",
            "呼噜…全屏都是亮晶晶的小鱼干…Zzz…"
        };
        private static readonly string[] LinesWakeUp = new string[]
        {
            "唔嗯？天亮了吗……刚才我才没有在偷懒睡觉！",
            "唔哇…被你吵醒啦，人家明明只是闭目养神！",
            "哈啊…醒了醒了，继续陪你干活就是啦~",
            "揉揉眼睛…星光系统重新上线，随时待命！"
        };
        private static readonly string[] LinesIdleChat = new string[]
        {
            "在做什么呀？需要我给你加个幸运 Buff 吗？",
            "叮咚～记得保存文件哦，防止意外闪退！",
            "悄悄告诉你，我头上的四角星其实在帮你收集灵感呢～",
            "工作累了就点点我吧，我会一直在这儿陪你的。",
            "喝口温水再继续吧，本小姐替你看着进度条呢♪",
            "写代码的时候坐姿要端正哦，不然猫耳雷达会报警哒！",
            "刚刚飘过一颗赛博流星，我替你许了“零 Bug”的愿望✨",
            "中键点我可以投喂小鱼干，双击还有惊喜加油哦～",
            "觉得太安静的话，可以摸摸我的猫耳或者戳戳脸蛋呀！",
            "不管忙到几点，只要回头就能在屏幕上看到我哦～",
            "今天的风儿甚是喧嚣，但你的思路一定超级清晰！",
            "要不要点一下「✦ 额度」看看今天的配额还剩多少呀？"
        };

        private readonly string _dataDir;
        private readonly string _pluginRoot;
        private readonly string _stateFile;
        private readonly string _commandFile;
        private readonly string _workStatusFile;
        private readonly string _runtimeFile;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly Random _rng = new Random();

        private PetConfig _cfg = new PetConfig();
        private Dictionary<string, SpriteAnimation> _anims = new Dictionary<string, SpriteAnimation>();

        // UI elements
        private Grid _rootGrid;
        private Border _bubbleBorder;
        private TextBlock _bubbleText;
        private StackPanel _hoverBar;
        private Border _nameTag;
        private TextBlock _nameTagText;
        private Button _hoverQuotaBtn;
        private Grid _petHost;
        private Image _petTailImage;
        private ScaleTransform _petTailFlipScale;
        private BitmapSource[] _poseTailFrames;
        private double _tailPhase = 0.0;
        private double _tailSpeed = 1.65;
        private double _tailAmp = 0.34;
        private double _tailBias = -0.04;
        private double _tailOpacity = 0.0;
        private Image _petPrevImage;
        private ScaleTransform _petPrevFlipScale;
        private Image _petImage;
        private Canvas _fxCanvas;
        private WpfPath[] _orbitStars;
        private Point[] _orbitStarCenters;
        private WpfPath _snackFishPath;
        private WpfEllipse _blushLeft;
        private WpfEllipse _blushRight;
        private TextBlock _musicNote;
        private readonly List<EffectParticle> _effectParticles = new List<EffectParticle>();
        private Point _lastPointerLocal = new Point(-1000, -1000);
        private DateTime _lastEffectEmitUtc = DateTime.MinValue;
        private double _effectPhase;
        private ScaleTransform _petFlipScale;
        private ScaleTransform _petPoseScale;
        private RotateTransform _petPoseRotate;
        private TranslateTransform _petPoseTranslate;
        private Border _quotaCard;
        private StackPanel _quotaBody;
        private TextBlock _quotaHeaderTime;
        private Button _quotaRefreshBtn;

        // Animation & State machine + smooth cross-fade / squash-stretch blending
        private string _currentAction = "idle";
        private int _currentPriority = PRI_IDLE_SLEEP;
        private bool _loopForever = true;
        private int _targetCycles = 0;
        private int _cyclesCompleted = 0;
        private int _frameIndex = 0;
        private bool _sleepDozePhase = false;
        private int _sleepDozeDir = -1;
        private double _frameAccumMs = 0.0;
        private DateTime _lastRenderUtc = DateTime.UtcNow;
        private DateTime _bubbleHideUtc = DateTime.MinValue;
        private DateTime _lastInteractionUtc = DateTime.UtcNow;
        private DateTime _startupUtc = DateTime.UtcNow;
        private DateTime _nightWakeGraceUntilUtc = DateTime.MinValue;
        private DateTime _nextAutoActionUtc = DateTime.UtcNow.AddSeconds(7);
        private DateTime _nextSleepDreamUtc = DateTime.UtcNow.AddSeconds(120);
        private string _lastSpokenLine = "";

        // Smooth transition & living motion state
        private double _blendElapsedSec = 1.0;
        private double _blendDurationSec = 0.22;
        private double _settleElapsedSec = 1.0;
        private double _settleDurationSec = 0.34;
        private double _settleAmpY = 0.0;      // positive = gentle squash down, negative = joyful hop up
        private double _settleSquash = 0.0;    // subtle vertical squash/stretch factor
        private double _breathPhase = 0.0;
        private double _hoverLeanTargetDeg = 0.0;
        private double _hoverLeanCurrentDeg = 0.0;

        // Patrol (2D walk across full screen/window with smooth ease-in/ease-out) state
        private bool _isWalking = false;
        private bool _walkPausedByHover = false;
        private bool _contextMenuOpen = false;
        private double _walkTargetLeft = 0;
        private double _walkTargetTop = 0;
        private double _walkSpeedPxPerSec = 94.0;
        private double _walkCurSpeed = 0.0;
        private double _walkElapsedSec = 0.0;
        private double _walkFacingSign = 1.0;

        // Track last disk-loaded position so external quota refreshes never snap pet back while roaming
        private string _diskDisplayMode = "";
        private string _diskAnchor = "";
        private int _diskOffsetX = int.MinValue;
        private int _diskOffsetY = int.MinValue;

        // Gravity fall state
        private bool _isFalling = false;
        private double _fallVelocity = 0.0;
        private double _fallTargetTop = 0.0;

        // Drag & rich pointer interaction state
        private bool _isDragging = false;
        private bool _potentialTap = false;
        private Point _dragStartScreen;
        private double _dragStartLeft;
        private double _dragStartTop;
        private double _dragLastX = 0;
        private int _dragLastDir = 0;
        private int _dragShakeCount = 0;
        private DateTime _dragLastShakeUtc = DateTime.MinValue;
        private DateTime _lastDizzyUtc = DateTime.MinValue;
        private DateTime _mouseDownUtc = DateTime.MinValue;
        private Point _mouseDownLocal;
        private DateTime _lastSingleTapUtc = DateTime.MinValue;
        private List<DateTime> _recentTaps = new List<DateTime>();
        private double _headPetAccum = 0;
        private double _lastHeadX = -1;
        private DateTime _lastHeadPetUtc = DateTime.MinValue;
        private double _bodyTeaseAccum = 0;
        private double _lastBodyX = -1;
        private DateTime _lastBodyTeaseUtc = DateTime.MinValue;
        private double _hairInteractAccum;
        private double _tailInteractAccum;
        private double _lastHairX = -1;
        private double _lastTailX = -1;
        private DateTime _lastHairInteractUtc = DateTime.MinValue;
        private DateTime _lastTailInteractUtc = DateTime.MinValue;
        private double _actionElapsedSec;
        private double _actionDurationSec;
        private DateTime _hoverEnterUtc = DateTime.MinValue;
        private DateTime _lastHoverGreetUtc = DateTime.MinValue;
        private bool _hoverGreetedThisVisit = false;

        // IPC / polling state
        private DateTime _lastStateWriteUtc = DateTime.MinValue;
        private long _lastCommandId = 0;
        private long _lastWorkTs = 0;
        private bool _isRefreshingQuota = false;
        private DateTime _lastAutoRefreshUtc = DateTime.UtcNow;
        private DateTime _lastRuntimeWriteUtc = DateTime.MinValue;
        private bool _lastAnchorFound = false;
        private string _lastAntigravityRect = "";
        private Rect _lastAnchorArea = Rect.Empty;
        private bool _hasLastAnchorArea = false;
        private Dictionary<string, object> _lastSnapshot = null;

        private DispatcherTimer _anchorTimer;
        private DispatcherTimer _pollTimer;
        private DispatcherTimer _hoverHideTimer;

        public OverlayWindow(string dataDir, string pluginRoot)
        {
            _dataDir = dataDir;
            _pluginRoot = pluginRoot;
            _stateFile = Path.Combine(_dataDir, "state.json");
            _commandFile = Path.Combine(_dataDir, "overlay_command.json");
            _workStatusFile = Path.Combine(_dataDir, "work_status.json");
            _runtimeFile = Path.Combine(_dataDir, "overlay_runtime.json");

            _json.MaxJsonLength = 10 * 1024 * 1024;

            Title = "GeminiChanOverlay";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            InitLastCommandId();
            LoadAnimations();
            BuildUi();

            SourceInitialized += delegate
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                NativeWin32.HideFromAltTab(hwnd);
                UpdateAnchorPosition(true);
            };
            Loaded += delegate
            {
                UpdateAnchorPosition(true);
                WriteRuntimeDiagnostics(true);
            };

            LoadStateAndApply(true);

            CompositionTarget.Rendering += OnRenderFrame;

            _anchorTimer = new DispatcherTimer();
            _anchorTimer.Interval = TimeSpan.FromMilliseconds(75);
            _anchorTimer.Tick += delegate { UpdateAnchorPosition(false); };
            _anchorTimer.Start();

            _pollTimer = new DispatcherTimer();
            _pollTimer.Interval = TimeSpan.FromMilliseconds(350);
            _pollTimer.Tick += OnPollTick;
            _pollTimer.Start();

            _hoverHideTimer = new DispatcherTimer();
            _hoverHideTimer.Interval = TimeSpan.FromMilliseconds(650);
            _hoverHideTimer.Tick += delegate
            {
                _hoverHideTimer.Stop();
                if (!_petHost.IsMouseOver && !_hoverBar.IsMouseOver && !_quotaCard.IsMouseOver)
                {
                    _hoverBar.Visibility = Visibility.Hidden;
                    if (_walkPausedByHover)
                    {
                        _walkPausedByHover = false;
                        if (_cfg.PatrolEnabled && !_cfg.Pinned && !_contextMenuOpen && _quotaCard.Visibility != Visibility.Visible)
                        {
                            _nextAutoActionUtc = DateTime.UtcNow.AddSeconds(3.5 + _rng.Next(4));
                        }
                    }
                }
            };

            // Startup greeting with time-aware line
            if (_cfg.Sleeping)
            {
                TransitionAction("sleep", PRI_IDLE_SLEEP, 0, true, "Zzz…小憩中，点我就能叫醒哦…", 3600, true);
            }
            else
            {
                TransitionAction("greeting", PRI_GREETING, 1, false, PickStartupGreeting(), 4000, true);
            }
        }

        private string PickStartupGreeting()
        {
            int h = DateTime.Now.Hour;
            if (h >= 6 && h < 12) return "早安！新的一天，先喝口水再开工吧～";
            if (h >= 18 && h < 23) return "晚上好呀，今天辛苦啦，让我陪你一会儿吧！";
            if (h >= 23 || h < 6) return "都这么晚了还在熬夜吗……我陪你，但不许太拼命哦。";
            return PickRandom(LinesGreetingGeneral);
        }

        private string PickRandom(string[] pool)
        {
            if (pool == null || pool.Length == 0) return "";
            if (pool.Length == 1) return pool[0];
            string picked = pool[_rng.Next(pool.Length)];
            for (int i = 0; i < 3 && picked == _lastSpokenLine; i++)
            {
                picked = pool[_rng.Next(pool.Length)];
            }
            _lastSpokenLine = picked;
            return picked;
        }

        private string PickContextualWalkLine(double destX, double destY, Rect area)
        {
            double rx = area.Width > 10 ? (destX - area.Left) / area.Width : 0.5;
            double ry = area.Height > 10 ? (destY - area.Top) / area.Height : 0.5;
            if (_rng.NextDouble() < 0.45)
            {
                if (ry < 0.25) return "去屏幕高处看看风景，视野超开阔～";
                if (ry > 0.72) return "溜达到下面转转，顺便踩踩任务栏边沿♪";
                if (rx < 0.28) return "去左边逛逛，看看侧边栏里有没有新秘密～";
                if (rx > 0.72) return "往右边散步去咯，顺便给你留出大块工作区✨";
            }
            return PickRandom(LinesWalk);
        }

        private static string NormalizeActionName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "idle";
            string s = raw.Trim().ToLowerInvariant();
            if (s == "wink") return "happy_pet";
            if (s == "wave") return "greeting";
            if (s == "angry") return "tsundere";
            if (s == "greeting" || s == "idle" || s == "idle_breathe" || s == "walk" || s == "happy_pet" ||
                s == "dragged" || s == "sleep" || s == "tsundere" || s == "sigh" ||
                s == "hair_breeze" || s == "star_orbit" || s == "tail_swish" || s == "stretch" ||
                s == "cheer_jump" || s == "snack_eat" || s == "curious_tilt")
            {
                return s;
            }
            return "idle";
        }

        private bool IsProgrammaticAction(string action)
        {
            return action == "happy_pet" || action == "hair_breeze" || action == "star_orbit" ||
                action == "tail_swish" || action == "stretch" || action == "cheer_jump" ||
                action == "snack_eat" || action == "curious_tilt";
        }

        private double GetProgrammaticActionDuration(string action)
        {
            if (!IsProgrammaticAction(action)) return 0.0;
            if (action == "happy_pet") return 2.8;
            if (action == "hair_breeze") return 3.2;
            if (action == "star_orbit") return 3.0;
            if (action == "tail_swish") return 2.6;
            if (action == "stretch") return 3.4;
            if (action == "cheer_jump") return 2.8;
            if (action == "snack_eat") return 3.0;
            if (action == "curious_tilt") return 2.4;
            return 0.0;
        }

        private void InitLastCommandId()
        {
            try
            {
                if (File.Exists(_commandFile))
                {
                    string raw = File.ReadAllText(_commandFile, Encoding.UTF8);
                    Dictionary<string, object> cmdObj = _json.Deserialize<Dictionary<string, object>>(raw);
                    if (cmdObj != null)
                    {
                        _lastCommandId = GetLong(cmdObj, "id", 0);
                    }
                }
            }
            catch { }
        }

        private void WriteRuntimeDiagnostics(bool force)
        {
            try
            {
                DateTime now = DateTime.UtcNow;
                if (!force && (now - _lastRuntimeWriteUtc).TotalSeconds < 5.0) return;
                _lastRuntimeWriteUtc = now;
                Dictionary<string, object> info = new Dictionary<string, object>();
                info["pid"] = Process.GetCurrentProcess().Id;
                info["desktop"] = NativeWin32.GetCurrentDesktopName();
                info["display_mode"] = _cfg.DisplayMode;
                info["anchor"] = _cfg.Anchor;
                info["is_visible"] = IsVisible;
                info["anchor_found"] = _lastAnchorFound;
                info["antigravity_rect"] = _lastAntigravityRect;
                info["left"] = Math.Round(Left, 1);
                info["top"] = Math.Round(Top, 1);
                info["actual_width"] = Math.Round(ActualWidth, 1);
                info["actual_height"] = Math.Round(ActualHeight, 1);
                info["current_action"] = _currentAction;
                info["animations_loaded"] = _anims.Count;
                info["patrol_enabled"] = _cfg.PatrolEnabled;
                info["snap_to_bottom"] = _cfg.SnapToBottom;
                info["updated_utc"] = now.ToString("o");
                Directory.CreateDirectory(_dataDir);
                File.WriteAllText(_runtimeFile, _json.Serialize(info), new UTF8Encoding(false));
            }
            catch { }
        }

        private void LoadAnimations()
        {
            string animDir = Path.Combine(_pluginRoot, "assets", "animations");
            string manifestPath = Path.Combine(animDir, "manifest.json");
            if (File.Exists(manifestPath))
            {
                try
                {
                    string raw = File.ReadAllText(manifestPath, Encoding.UTF8);
                    Dictionary<string, object> root = _json.Deserialize<Dictionary<string, object>>(raw);
                    Dictionary<string, object> actions = GetDict(root, "actions");
                    if (actions != null)
                    {
                        foreach (KeyValuePair<string, object> kv in actions)
                        {
                            Dictionary<string, object> spec = kv.Value as Dictionary<string, object>;
                            if (spec == null) continue;
                            string sheetFile = Path.Combine(animDir, GetStr(spec, "sheet", kv.Key + ".png"));
                            if (!File.Exists(sheetFile)) continue;

                            int frames = GetInt(spec, "frames", 1);
                            int cols = Math.Max(1, GetInt(spec, "cols", 1));
                            int fw = GetInt(spec, "frame_w", 360);
                            int fh = GetInt(spec, "frame_h", 640);
                            int defDelay = Math.Max(40, GetInt(spec, "delay_ms", 100));

                            BitmapImage sheet = new BitmapImage();
                            sheet.BeginInit();
                            sheet.CacheOption = BitmapCacheOption.OnLoad;
                            sheet.UriSource = new Uri(sheetFile, UriKind.Absolute);
                            sheet.EndInit();
                            sheet.Freeze();

                            BitmapSource[] slices = new BitmapSource[frames];
                            int[] delays = new int[frames];
                            ArrayList rawDelays = spec.ContainsKey("delays") ? spec["delays"] as ArrayList : null;

                            for (int f = 0; f < frames; f++)
                            {
                                int c = f % cols;
                                int r = f / cols;
                                int rx = c * fw;
                                int ry = r * fh;
                                int cw = Math.Min(fw, sheet.PixelWidth - rx);
                                int ch = Math.Min(fh, sheet.PixelHeight - ry);
                                if (cw <= 0 || ch <= 0)
                                {
                                    slices[f] = sheet;
                                }
                                else
                                {
                                    CroppedBitmap cb = new CroppedBitmap(sheet, new Int32Rect(rx, ry, cw, ch));
                                    cb.Freeze();
                                    slices[f] = cb;
                                }

                                int d = defDelay;
                                if (rawDelays != null && f < rawDelays.Count && rawDelays[f] != null)
                                {
                                    try { d = Convert.ToInt32(rawDelays[f]); } catch { d = defDelay; }
                                }
                                delays[f] = Math.Max(40, d);
                            }

                            _anims[kv.Key] = new SpriteAnimation
                            {
                                Name = kv.Key,
                                Frames = slices,
                                DelaysMs = delays,
                                FrameW = fw,
                                FrameH = fh
                            };
                        }
                    }
                }
                catch { }
            }

            // Keep a sigh-free standing micro-motion ("idle_breathe") from the first 12 frames of animations/idle.png
            // (frames 0..11 are calm arm-crossed blink/sway before the sighing frames start), mirrored smoothly.
            SpriteAnimation rawIdleAnim;
            if (_anims.TryGetValue("idle", out rawIdleAnim) && rawIdleAnim.Frames != null && rawIdleAnim.Frames.Length >= 12)
            {
                int half = 12;
                BitmapSource[] calmFrames = new BitmapSource[half * 2];
                int[] calmDelays = new int[half * 2];
                for (int i = 0; i < half; i++)
                {
                    calmFrames[i] = rawIdleAnim.Frames[i];
                    calmDelays[i] = 110;
                    calmFrames[half * 2 - 1 - i] = rawIdleAnim.Frames[i];
                    calmDelays[half * 2 - 1 - i] = 110;
                }
                _anims["idle_breathe"] = new SpriteAnimation
                {
                    Name = "idle_breathe",
                    Frames = calmFrames,
                    DelaysMs = calmDelays,
                    FrameW = rawIdleAnim.FrameW,
                    FrameH = rawIdleAnim.FrameH
                };
            }

            // Load pre-baked 17-frame soft S-bend fluffy tail sheet for full-body portrait actions
            string poseTailFile = Path.Combine(animDir, "pose_tail.png");
            string posesNoTailDir = Path.Combine(_pluginRoot, "assets", "poses_notail");
            bool hasDynamicTail = false;
            if (File.Exists(poseTailFile) && File.Exists(Path.Combine(posesNoTailDir, "idle.png")))
            {
                try
                {
                    BitmapImage tSheet = new BitmapImage();
                    tSheet.BeginInit();
                    tSheet.CacheOption = BitmapCacheOption.OnLoad;
                    tSheet.UriSource = new Uri(poseTailFile, UriKind.Absolute);
                    tSheet.EndInit();
                    tSheet.Freeze();
                    int tCols = 6, tCount = 17;
                    int tfw = tSheet.PixelWidth / tCols;
                    int tfh = tSheet.PixelHeight / 3;
                    if (tfw > 0 && tfh > 0)
                    {
                        BitmapSource[] tSlices = new BitmapSource[tCount];
                        for (int i = 0; i < tCount; i++)
                        {
                            int tc = i % tCols, tr = i / tCols;
                            CroppedBitmap cb = new CroppedBitmap(tSheet, new Int32Rect(tc * tfw, tr * tfh, tfw, tfh));
                            cb.Freeze();
                            tSlices[i] = cb;
                        }
                        _poseTailFrames = tSlices;
                        hasDynamicTail = true;
                    }
                }
                catch { }
            }

            // Use crisp standing illustration (no-tail layer when dynamic tail rig is active, else fallback to poses_png)
            string posesDir = hasDynamicTail ? posesNoTailDir : Path.Combine(_pluginRoot, "assets", "poses_png");
            string idlePortraitFile = Path.Combine(posesDir, "idle.png");
            if (File.Exists(idlePortraitFile))
            {
                try
                {
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(idlePortraitFile, UriKind.Absolute);
                    bmp.EndInit();
                    bmp.Freeze();
                    _anims["idle"] = new SpriteAnimation
                    {
                        Name = "idle",
                        Frames = new BitmapSource[] { bmp },
                        DelaysMs = new int[] { 250 },
                        FrameW = bmp.PixelWidth,
                        FrameH = bmp.PixelHeight
                    };
                }
                catch { }
            }

            string[] poseNames = new string[] { "idle", "wink", "wave", "sigh", "angry" };
            for (int i = 0; i < poseNames.Length; i++)
            {
                string poseFile = Path.Combine(posesDir, poseNames[i] + ".png");
                if (!File.Exists(poseFile)) continue;
                try
                {
                    BitmapImage pose = new BitmapImage();
                    pose.BeginInit();
                    pose.CacheOption = BitmapCacheOption.OnLoad;
                    pose.UriSource = new Uri(poseFile, UriKind.Absolute);
                    pose.EndInit();
                    pose.Freeze();
                    _anims["pose_" + poseNames[i]] = CreatePoseAnimation("pose_" + poseNames[i], pose);
                }
                catch { }
            }

            // All expressive actions use the same 949x1600 full-body portrait scale; never use the old close-up sheet.
            SpriteAnimation poseIdle;
            SpriteAnimation poseWink;
            SpriteAnimation poseWave;
            SpriteAnimation poseAngry;
            if (!_anims.TryGetValue("pose_idle", out poseIdle)) _anims.TryGetValue("idle", out poseIdle);
            if (!_anims.TryGetValue("pose_wink", out poseWink)) poseWink = poseIdle;
            if (!_anims.TryGetValue("pose_wave", out poseWave)) poseWave = poseIdle;
            if (!_anims.TryGetValue("pose_angry", out poseAngry)) poseAngry = poseIdle;
            if (poseIdle != null && poseWink != null && poseWave != null)
            {
                _anims["happy_pet"] = CreateActionAnimation("happy_pet", 520, poseWink.Frames[0], poseWave.Frames[0], poseWink.Frames[0]);
                _anims["hair_breeze"] = CreateActionAnimation("hair_breeze", 560, poseWave.Frames[0], poseIdle.Frames[0]);
                _anims["star_orbit"] = CreateActionAnimation("star_orbit", 500, poseWink.Frames[0], poseWave.Frames[0]);
                _anims["tail_swish"] = CreateActionAnimation("tail_swish", 460, poseWink.Frames[0], poseAngry.Frames[0]);
                _anims["stretch"] = CreateActionAnimation("stretch", 620, poseWave.Frames[0], poseIdle.Frames[0]);
                _anims["cheer_jump"] = CreateActionAnimation("cheer_jump", 340, poseWave.Frames[0], poseWink.Frames[0]);
                _anims["snack_eat"] = CreateActionAnimation("snack_eat", 300, poseWink.Frames[0], poseWave.Frames[0]);
                _anims["curious_tilt"] = CreateActionAnimation("curious_tilt", 580, poseIdle.Frames[0], poseWink.Frames[0]);
            }
        }

        private SpriteAnimation CreatePoseAnimation(string name, BitmapSource image)
        {
            return new SpriteAnimation
            {
                Name = name,
                Frames = new BitmapSource[] { image },
                DelaysMs = new int[] { 250 },
                FrameW = image.PixelWidth,
                FrameH = image.PixelHeight
            };
        }

        private SpriteAnimation CreateActionAnimation(string name, int delayMs, params BitmapSource[] frames)
        {
            int[] delays = new int[frames.Length];
            for (int i = 0; i < delays.Length; i++) delays[i] = delayMs;
            return new SpriteAnimation
            {
                Name = name,
                Frames = frames,
                DelaysMs = delays,
                FrameW = frames[0].PixelWidth,
                FrameH = frames[0].PixelHeight
            };
        }

        private void BuildUi()
        {
            _rootGrid = new Grid();
            _rootGrid.Background = Brushes.Transparent;

            StackPanel outerStack = new StackPanel();
            outerStack.Orientation = Orientation.Vertical;
            outerStack.HorizontalAlignment = HorizontalAlignment.Center;
            outerStack.Margin = new Thickness(14, 8, 14, 8);

            // Speech bubble (centered directly above head)
            _bubbleBorder = new Border();
            _bubbleBorder.MaxWidth = 248;
            _bubbleBorder.Padding = new Thickness(12, 7, 12, 7);
            _bubbleBorder.Margin = new Thickness(0, 0, 0, 6);
            _bubbleBorder.CornerRadius = new CornerRadius(13);
            _bubbleBorder.BorderThickness = new Thickness(1);
            _bubbleBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(195, 168, 148, 255));
            _bubbleBorder.Background = new LinearGradientBrush(
                Color.FromArgb(240, 26, 22, 48),
                Color.FromArgb(236, 42, 32, 74),
                45.0);
            _bubbleBorder.Effect = new DropShadowEffect
            {
                Color = Color.FromRgb(12, 8, 30),
                BlurRadius = 12,
                ShadowDepth = 2,
                Opacity = 0.5
            };
            _bubbleBorder.Visibility = Visibility.Collapsed;
            _bubbleBorder.IsHitTestVisible = false;
            _bubbleBorder.SizeChanged += delegate(object s, SizeChangedEventArgs ev)
            {
                if (_isDragging && ev.HeightChanged)
                {
                    double dh = ev.NewSize.Height - ev.PreviousSize.Height;
                    if (Math.Abs(dh) > 0.5)
                    {
                        Top -= dh;
                        _dragStartTop -= dh;
                    }
                }
            };

            _bubbleText = new TextBlock();
            _bubbleText.Foreground = new SolidColorBrush(Color.FromRgb(245, 241, 255));
            _bubbleText.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _bubbleText.FontSize = 12;
            _bubbleText.TextWrapping = TextWrapping.Wrap;
            _bubbleText.TextAlignment = TextAlignment.Center;
            _bubbleBorder.Child = _bubbleText;
            outerStack.Children.Add(_bubbleBorder);

            // Hover pill bar in a fixed-height slot so showing/hiding it NEVER shifts the pet vertically!
            Grid hoverSlot = new Grid();
            hoverSlot.Height = 28;
            hoverSlot.HorizontalAlignment = HorizontalAlignment.Center;
            hoverSlot.Margin = new Thickness(0, 0, 0, 2);

            _hoverBar = new StackPanel();
            _hoverBar.Orientation = Orientation.Horizontal;
            _hoverBar.HorizontalAlignment = HorizontalAlignment.Center;
            _hoverBar.VerticalAlignment = VerticalAlignment.Center;
            _hoverBar.Visibility = Visibility.Hidden;
            _hoverBar.MouseEnter += delegate
            {
                _hoverHideTimer.Stop();
                PauseWalkForHover();
            };
            _hoverBar.MouseLeave += delegate { _hoverHideTimer.Start(); };

            _nameTag = new Border();
            _nameTag.Padding = new Thickness(8, 2, 8, 2);
            _nameTag.CornerRadius = new CornerRadius(99);
            _nameTag.Background = new SolidColorBrush(Color.FromArgb(220, 24, 20, 44));
            _nameTag.BorderBrush = new SolidColorBrush(Color.FromArgb(165, 160, 140, 255));
            _nameTag.BorderThickness = new Thickness(1);
            _nameTagText = new TextBlock
            {
                Foreground = new SolidColorBrush(Color.FromRgb(226, 218, 255)),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold
            };
            _nameTag.Child = _nameTagText;
            _hoverBar.Children.Add(_nameTag);

            _hoverQuotaBtn = MakeSmallButton("✦ 额度/余额");
            _hoverQuotaBtn.Margin = new Thickness(5, 0, 0, 0);
            _hoverQuotaBtn.Padding = new Thickness(9, 2, 9, 2);
            _hoverQuotaBtn.MinHeight = 22;
            _hoverQuotaBtn.FontSize = 10.5;
            _hoverQuotaBtn.ToolTip = "点击查看 Google AI 订阅额度与 DeepSeek 余额";
            _hoverQuotaBtn.Click += delegate { ToggleQuotaCard(); };
            _hoverBar.Children.Add(_hoverQuotaBtn);

            hoverSlot.Children.Add(_hoverBar);
            outerStack.Children.Add(hoverSlot);

            // Pet sprite host (consistent height box, bottom-aligned so feet stay grounded across actions)
            _petHost = new Grid();
            _petHost.HorizontalAlignment = HorizontalAlignment.Center;
            _petHost.VerticalAlignment = VerticalAlignment.Bottom;
            _petHost.Background = Brushes.Transparent;
            _petHost.Cursor = Cursors.Hand;
            _petHost.RenderTransformOrigin = new Point(0.5, 1.0);

            _petPoseScale = new ScaleTransform(1.0, 1.0);
            _petPoseRotate = new RotateTransform(0.0);
            _petPoseTranslate = new TranslateTransform(0.0, 0.0);
            TransformGroup hostGroup = new TransformGroup();
            hostGroup.Children.Add(_petPoseScale);
            hostGroup.Children.Add(_petPoseRotate);
            hostGroup.Children.Add(_petPoseTranslate);
            _petHost.RenderTransform = hostGroup;

            // Core torso hit-test cushion (alpha=1 invisible layer stretched across central body) so clicking between legs/ribbons never slips through!
            Border hitCushion = new Border();
            hitCushion.HorizontalAlignment = HorizontalAlignment.Stretch;
            hitCushion.VerticalAlignment = VerticalAlignment.Stretch;
            hitCushion.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
            hitCushion.Margin = new Thickness(24, 16, 24, 4);

            // Dynamic fluffy cat-tail layer tucked behind thighs for all portrait-backed actions (zero hard lines!)
            _petTailImage = new Image();
            _petTailImage.Stretch = Stretch.Uniform;
            _petTailImage.HorizontalAlignment = HorizontalAlignment.Center;
            _petTailImage.VerticalAlignment = VerticalAlignment.Bottom;
            _petTailImage.IsHitTestVisible = false;
            _petTailImage.Opacity = 0.0;
            _petTailImage.SnapsToDevicePixels = false;
            _petTailImage.UseLayoutRounding = false;
            RenderOptions.SetBitmapScalingMode(_petTailImage, BitmapScalingMode.Fant);
            _petTailFlipScale = new ScaleTransform(1.0, 1.0);
            _petTailImage.RenderTransformOrigin = new Point(0.5, 1.0);
            _petTailImage.RenderTransform = _petTailFlipScale;

            // Previous-action layer for smooth cross-fade blending (prevents jarring hard cuts)
            _petPrevImage = new Image();
            _petPrevImage.Stretch = Stretch.Uniform;
            _petPrevImage.HorizontalAlignment = HorizontalAlignment.Center;
            _petPrevImage.VerticalAlignment = VerticalAlignment.Bottom;
            _petPrevImage.IsHitTestVisible = false;
            _petPrevImage.Opacity = 0.0;
            _petPrevImage.SnapsToDevicePixels = false;
            _petPrevImage.UseLayoutRounding = false;
            RenderOptions.SetBitmapScalingMode(_petPrevImage, BitmapScalingMode.Fant);
            _petPrevFlipScale = new ScaleTransform(1.0, 1.0);
            _petPrevImage.RenderTransformOrigin = new Point(0.5, 1.0);
            _petPrevImage.RenderTransform = _petPrevFlipScale;

            _petImage = new Image();
            _petImage.Stretch = Stretch.Uniform;
            _petImage.HorizontalAlignment = HorizontalAlignment.Center;
            _petImage.VerticalAlignment = VerticalAlignment.Bottom;
            _petImage.Cursor = Cursors.Hand;
            _petImage.SnapsToDevicePixels = false;
            _petImage.UseLayoutRounding = false;
            RenderOptions.SetBitmapScalingMode(_petImage, BitmapScalingMode.Fant);

            _petFlipScale = new ScaleTransform(1.0, 1.0);
            _petImage.RenderTransformOrigin = new Point(0.5, 1.0);
            _petImage.RenderTransform = _petFlipScale;

            _petHost.MouseEnter += delegate
            {
                _hoverHideTimer.Stop();
                _hoverEnterUtc = DateTime.UtcNow;
                _hoverGreetedThisVisit = false;
                PauseWalkForHover();
                if (_cfg.ShowNameOnHover || _cfg.QuotaEnabled)
                {
                    _nameTag.Visibility = _cfg.ShowNameOnHover ? Visibility.Visible : Visibility.Collapsed;
                    _nameTagText.Text = (_currentAction == "sleep" ? "💤 " : "✦ ") + _cfg.Name;
                    _hoverQuotaBtn.Visibility = _cfg.QuotaEnabled ? Visibility.Visible : Visibility.Collapsed;
                    _hoverBar.Visibility = Visibility.Visible;
                }
            };
            _petHost.MouseLeave += delegate
            {
                _lastHeadX = -1;
                _lastBodyX = -1;
                _lastHairX = -1;
                _lastTailX = -1;
                _lastPointerLocal = new Point(-1000, -1000);
                _hoverEnterUtc = DateTime.MinValue;
                _hoverLeanTargetDeg = 0.0;
                _hoverHideTimer.Start();
            };
            _petHost.MouseLeftButtonDown += OnPetMouseDown;
            _petHost.MouseMove += OnPetMouseMove;
            _petHost.MouseLeftButtonUp += OnPetMouseUp;
            _petHost.MouseRightButtonDown += OnPetRightButtonDown;
            _petHost.MouseRightButtonUp += OnPetRightClick;
            _petHost.MouseDown += OnPetAuxMouseDown;
            _petHost.MouseWheel += OnPetMouseWheel;

            _petHost.Children.Add(hitCushion);
            _petHost.Children.Add(_petTailImage);
            _petHost.Children.Add(_petPrevImage);
            _petHost.Children.Add(_petImage);

            _fxCanvas = new Canvas();
            _fxCanvas.ClipToBounds = false;
            _fxCanvas.IsHitTestVisible = false;
            _fxCanvas.HorizontalAlignment = HorizontalAlignment.Stretch;
            _fxCanvas.VerticalAlignment = VerticalAlignment.Stretch;
            _snackFishPath = CreateFxPath(new SolidColorBrush(Color.FromArgb(235, 255, 224, 145)), 1.5);
            _snackFishPath.Fill = new SolidColorBrush(Color.FromArgb(105, 255, 212, 125));
            _fxCanvas.Children.Add(_snackFishPath);
            _blushLeft = CreateBlushGlow();
            _blushRight = CreateBlushGlow();
            _musicNote = new TextBlock
            {
                Text = "♪",
                FontFamily = new FontFamily("Segoe UI Symbol"),
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromArgb(225, 255, 211, 240)),
                IsHitTestVisible = false,
                Opacity = 0.0
            };
            _fxCanvas.Children.Add(_blushLeft);
            _fxCanvas.Children.Add(_blushRight);
            _fxCanvas.Children.Add(_musicNote);
            _orbitStars = new WpfPath[4];
            _orbitStarCenters = new Point[4];
            Color[] starColors = new Color[]
            {
                Color.FromRgb(255, 224, 156),
                Color.FromRgb(133, 220, 255),
                Color.FromRgb(194, 157, 255),
                Color.FromRgb(255, 170, 213)
            };
            for (int i = 0; i < _orbitStars.Length; i++)
            {
                WpfPath star = new WpfPath();
                star.Data = CreateFourPointStarGeometry(7.5, 3.0);
                star.Fill = new SolidColorBrush(starColors[i]);
                star.Stroke = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255));
                star.StrokeThickness = 0.65;
                star.Effect = new DropShadowEffect
                {
                    Color = starColors[i],
                    BlurRadius = 9,
                    ShadowDepth = 0,
                    Opacity = 0.75
                };
                star.RenderTransformOrigin = new Point(0.5, 0.5);
                star.RenderTransform = new RotateTransform();
                _orbitStars[i] = star;
                _fxCanvas.Children.Add(star);
            }
            _petHost.Children.Add(_fxCanvas);
            outerStack.Children.Add(_petHost);

            // Quota popup card
            _quotaCard = new Border();
            _quotaCard.Width = 264;
            _quotaCard.Margin = new Thickness(0, 6, 0, 0);
            _quotaCard.Padding = new Thickness(12, 10, 12, 10);
            _quotaCard.CornerRadius = new CornerRadius(14);
            _quotaCard.BorderThickness = new Thickness(1);
            _quotaCard.BorderBrush = new SolidColorBrush(Color.FromArgb(180, 162, 144, 255));
            _quotaCard.Background = new SolidColorBrush(Color.FromArgb(245, 20, 19, 36));
            _quotaCard.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 16,
                ShadowDepth = 4,
                Opacity = 0.55
            };
            _quotaCard.Visibility = Visibility.Collapsed;
            _quotaCard.MouseEnter += delegate { _hoverHideTimer.Stop(); };
            _quotaCard.MouseLeave += delegate { _hoverHideTimer.Start(); };

            StackPanel cardStack = new StackPanel();
            Grid headGrid = new Grid();
            headGrid.Margin = new Thickness(0, 0, 0, 8);
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleCol = new StackPanel();
            TextBlock cardTitle = new TextBlock
            {
                Text = "✦ 实时订阅额度",
                Foreground = new SolidColorBrush(Color.FromRgb(226, 216, 255)),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 12.5,
                FontWeight = FontWeights.Bold
            };
            _quotaHeaderTime = new TextBlock
            {
                Text = "等待同步...",
                Foreground = new SolidColorBrush(Color.FromRgb(152, 146, 186)),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 10.5
            };
            titleCol.Children.Add(cardTitle);
            titleCol.Children.Add(_quotaHeaderTime);
            Grid.SetColumn(titleCol, 0);
            headGrid.Children.Add(titleCol);

            _quotaRefreshBtn = MakeSmallButton("刷新");
            _quotaRefreshBtn.Margin = new Thickness(6, 0, 5, 0);
            _quotaRefreshBtn.Click += delegate { TriggerAsyncQuotaRefresh(true); };
            Grid.SetColumn(_quotaRefreshBtn, 1);
            headGrid.Children.Add(_quotaRefreshBtn);

            Button closeBtn = MakeSmallButton("×");
            closeBtn.Click += delegate { if (_quotaCard.Visibility == Visibility.Visible) ToggleQuotaCard(); };
            Grid.SetColumn(closeBtn, 2);
            headGrid.Children.Add(closeBtn);

            cardStack.Children.Add(headGrid);

            _quotaBody = new StackPanel();
            cardStack.Children.Add(_quotaBody);
            _quotaCard.Child = cardStack;
            outerStack.Children.Add(_quotaCard);

            _rootGrid.Children.Add(outerStack);
            Content = _rootGrid;
        }

        private WpfPath CreateFxPath(Brush stroke, double thickness)
        {
            return new WpfPath
            {
                Data = Geometry.Empty,
                Fill = Brushes.Transparent,
                Stroke = stroke,
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                IsHitTestVisible = false
            };
        }

        private WpfEllipse CreateBlushGlow()
        {
            RadialGradientBrush blush = new RadialGradientBrush();
            blush.GradientStops.Add(new GradientStop(Color.FromArgb(125, 255, 127, 174), 0.0));
            blush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 127, 174), 1.0));
            return new WpfEllipse
            {
                Width = 25,
                Height = 14,
                Fill = blush,
                IsHitTestVisible = false,
                Opacity = 0.0
            };
        }

        private Geometry CreateFourPointStarGeometry(double outer, double inner)
        {
            Point center = new Point(outer, outer);
            Point[] points = new Point[]
            {
                new Point(outer, 0), new Point(outer + inner * 0.48, outer - inner * 0.48),
                new Point(outer * 2, outer), new Point(outer + inner * 0.48, outer + inner * 0.48),
                new Point(outer, outer * 2), new Point(outer - inner * 0.48, outer + inner * 0.48),
                new Point(0, outer), new Point(outer - inner * 0.48, outer - inner * 0.48)
            };
            PathFigure figure = new PathFigure();
            figure.StartPoint = points[0];
            figure.IsClosed = true;
            figure.IsFilled = true;
            for (int i = 1; i < points.Length; i++)
            {
                figure.Segments.Add(new LineSegment(points[i], true));
            }
            PathGeometry geometry = new PathGeometry();
            geometry.Figures.Add(figure);
            geometry.Freeze();
            return geometry;
        }

        private int FindOrbitStar(Point point)
        {
            if (_orbitStarCenters == null) return -1;
            for (int i = 0; i < _orbitStarCenters.Length; i++)
            {
                double dx = point.X - _orbitStarCenters[i].X;
                double dy = point.Y - _orbitStarCenters[i].Y;
                if ((dx * dx) + (dy * dy) <= 400.0) return i;
            }
            return -1;
        }

        private void SpawnEffectParticle(double x, double y, Color color, double size, double vx, double vy, double lifetime)
        {
            EffectParticle particle = null;
            for (int i = 0; i < _effectParticles.Count; i++)
            {
                if (!_effectParticles[i].Active)
                {
                    particle = _effectParticles[i];
                    break;
                }
            }
            if (particle == null)
            {
                if (_effectParticles.Count >= 32) return;
                particle = new EffectParticle();
                particle.Shape = new WpfEllipse();
                particle.Shape.IsHitTestVisible = false;
                particle.Shape.Visibility = Visibility.Collapsed;
                _effectParticles.Add(particle);
                _fxCanvas.Children.Add(particle.Shape);
            }
            particle.X = x;
            particle.Y = y;
            particle.VelocityX = vx;
            particle.VelocityY = vy;
            particle.Age = 0.0;
            particle.Lifetime = lifetime;
            particle.Active = true;
            particle.Shape.Width = size;
            particle.Shape.Height = size;
            particle.Shape.Fill = new SolidColorBrush(color);
            particle.Shape.Opacity = 0.9;
            particle.Shape.Visibility = Visibility.Visible;
            Canvas.SetLeft(particle.Shape, x - size * 0.5);
            Canvas.SetTop(particle.Shape, y - size * 0.5);
        }

        private bool IsPoseBackedAction(string act)
        {
            return act == "idle" || act == "happy_pet" || act == "hair_breeze" || act == "star_orbit" ||
                   act == "tail_swish" || act == "stretch" || act == "cheer_jump" || act == "snack_eat" ||
                   act == "curious_tilt";
        }

        private void UpdateDynamicPoseTail(double dtSec, bool pointerNearTail)
        {
            if (_petTailImage == null || _poseTailFrames == null || _poseTailFrames.Length == 0) return;
            bool active = IsPoseBackedAction(_currentAction);
            double targetOpacity = active ? 1.0 : 0.0;
            double fadeRate = active ? 11.0 : 14.0;
            _tailOpacity += (targetOpacity - _tailOpacity) * Math.Min(1.0, dtSec * fadeRate);
            if (_tailOpacity < 0.01)
            {
                _tailOpacity = 0.0;
                _petTailImage.Opacity = 0.0;
                return;
            }

            double targetSpeed = 1.65;
            double targetAmp = 0.34;
            double targetBias = -0.04;
            if (_currentAction == "tail_swish")
            {
                targetSpeed = 7.2;
                targetAmp = 0.98;
                targetBias = 0.08;
            }
            else if (_currentAction == "happy_pet" || _currentAction == "snack_eat" || _currentAction == "cheer_jump")
            {
                targetSpeed = 5.4;
                targetAmp = 0.78;
                targetBias = 0.14;
            }
            else if (_currentAction == "hair_breeze" || _currentAction == "stretch" || _currentAction == "star_orbit")
            {
                targetSpeed = 2.7;
                targetAmp = 0.56;
                targetBias = 0.16;
            }
            else if (_currentAction == "curious_tilt")
            {
                targetSpeed = 2.8;
                targetAmp = 0.28;
                targetBias = 0.42;
            }
            if (pointerNearTail && active)
            {
                targetSpeed = Math.Max(targetSpeed, 4.4);
                targetAmp = Math.Max(targetAmp, 0.64);
                targetBias = Math.Max(targetBias, 0.18);
            }

            double damp = Math.Min(1.0, dtSec * 5.5);
            _tailSpeed += (targetSpeed - _tailSpeed) * damp;
            _tailAmp += (targetAmp - _tailAmp) * damp;
            _tailBias += (targetBias - _tailBias) * damp;
            _tailPhase += dtSec * _tailSpeed;

            // Smooth S-bend wave mapped across 17 pre-baked high-res soft-bend tail frames
            double wave = Math.Max(-1.0, Math.Min(1.0, _tailBias + Math.Sin(_tailPhase) * _tailAmp));
            double norm = (wave + 1.0) * 0.5;
            int idx = (int)Math.Round(norm * (_poseTailFrames.Length - 1));
            if (idx < 0) idx = 0;
            if (idx >= _poseTailFrames.Length) idx = _poseTailFrames.Length - 1;

            _petTailImage.Source = _poseTailFrames[idx];
            _petTailFlipScale.ScaleX = _petFlipScale.ScaleX;
            _petTailImage.Height = _petImage.Height;
            _petTailImage.Opacity = _tailOpacity;
        }

        private double GetTailSideSign()
        {
            // Standing/portrait poses have the tail on the left (-1); walk.png faces left with tail on right (+1).
            double baseSide = (_currentAction == "walk") ? 1.0 : -1.0;
            return _petFlipScale.ScaleX < 0.0 ? -baseSide : baseSide;
        }

        private void UpdateInteractiveEffects(double dtSec, DateTime now)
        {
            if (_fxCanvas == null || _petHost.ActualWidth < 20 || _petHost.ActualHeight < 20) return;
            _effectPhase += dtSec;
            double width = _petHost.ActualWidth;
            double height = _petHost.ActualHeight;
            bool sleeping = _currentAction == "sleep";
            bool orbitFast = _currentAction == "star_orbit" || _currentAction == "cheer_jump" || _currentAction == "happy_pet";
            double orbitRate = sleeping ? 0.20 : (orbitFast ? 1.65 : (_isWalking ? 0.68 : 0.38));
            double orbitRadiusX = width * 0.40;
            double orbitRadiusY = height * 0.31;
            // Subtle trailing shift behind movement direction when walking
            double walkTrailX = _isWalking ? (_walkFacingSign * width * 0.08) : 0.0;
            double centerX = width * 0.5 + walkTrailX;
            double centerY = height * 0.43 + (sleeping ? height * 0.055 : 0.0);
            Point pointer = _lastPointerLocal;
            double tailSide = GetTailSideSign();
            bool pointerNearHair = pointer.Y >= height * 0.16 && pointer.Y <= height * 0.64 &&
                (pointer.X < width * 0.30 || pointer.X > width * 0.70);
            bool pointerNearTail = pointer.Y >= height * 0.65 && pointer.Y <= height * 0.92 &&
                (tailSide < 0.0 ? pointer.X < width * 0.48 : pointer.X > width * 0.52);
            UpdateDynamicPoseTail(dtSec, pointerNearTail);

            for (int i = 0; i < _orbitStars.Length; i++)
            {
                double angle = _effectPhase * orbitRate + i * Math.PI * 0.5;
                double x = centerX + Math.Cos(angle) * orbitRadiusX;
                double y = centerY + Math.Sin(angle) * orbitRadiusY;
                double pdx = x - pointer.X;
                double pdy = y - pointer.Y;
                double pd = Math.Sqrt(pdx * pdx + pdy * pdy);
                if (pd < 52.0 && pd > 0.1)
                {
                    double nudge = (52.0 - pd) * 0.20;
                    double pullOrPush = (i % 2 == 0) ? 1.0 : -1.0;
                    x += pdx / pd * nudge * pullOrPush;
                    y += pdy / pd * nudge * pullOrPush;
                    if ((now - _lastEffectEmitUtc).TotalMilliseconds > 170)
                    {
                        SpawnEffectParticle(x, y, Color.FromArgb(210, 255, 236, 177), 3.2,
                            (double)(_rng.Next(-20, 21)) * 0.35, -12.0, 0.72);
                        _lastEffectEmitUtc = now;
                    }
                }
                _orbitStarCenters[i] = new Point(x, y);
                Canvas.SetLeft(_orbitStars[i], x - 7.5);
                Canvas.SetTop(_orbitStars[i], y - 7.5);
                _orbitStars[i].Opacity = sleeping ? 0.34 + 0.09 * Math.Sin(_effectPhase + i) :
                    (orbitFast ? 0.88 + 0.12 * Math.Sin(_effectPhase * 5.0 + i) :
                    0.62 + 0.20 * Math.Sin(_effectPhase * 1.8 + i));
                RotateTransform starRotation = _orbitStars[i].RenderTransform as RotateTransform;
                if (starRotation != null) starRotation.Angle = _effectPhase * 58.0 + i * 31.0;
            }

            bool showHair = _currentAction == "hair_breeze" || pointerNearHair;
            bool showHeadAura = _currentAction == "happy_pet";
            bool showTailSparkle = _currentAction == "happy_pet" || _currentAction == "snack_eat" ||
                _currentAction == "cheer_jump" || _currentAction == "tail_swish" || _isWalking;

            bool showFish = _currentAction == "snack_eat";
            _snackFishPath.Opacity = showFish ? 0.95 : 0.0;
            _blushLeft.Opacity = showHeadAura ? 0.62 + 0.10 * Math.Sin(_effectPhase * 4.0) : 0.0;
            _blushRight.Opacity = _blushLeft.Opacity;
            _blushLeft.Width = 14;
            _blushLeft.Height = 7;
            _blushRight.Width = 14;
            _blushRight.Height = 7;
            Canvas.SetLeft(_blushLeft, width * 0.40 - 7.0);
            Canvas.SetLeft(_blushRight, width * 0.56 - 7.0);
            Canvas.SetTop(_blushLeft, height * 0.205);
            Canvas.SetTop(_blushRight, height * 0.205);
            _musicNote.Opacity = (_currentAction == "snack_eat" || _currentAction == "happy_pet" ||
                _currentAction == "cheer_jump") ? 0.78 + 0.22 * Math.Sin(_effectPhase * 5.0) : 0.0;
            Canvas.SetLeft(_musicNote, width * 0.64 + Math.Sin(_effectPhase * 2.2) * 5.0);
            Canvas.SetTop(_musicNote, height * 0.15 + Math.Sin(_effectPhase * 3.0) * 4.0);
            if (showFish)
            {
                double chew = Math.Sin(_actionElapsedSec * 10.0);
                double fishX = width * 0.5 + (_petFlipScale.ScaleX < 0.0 ? -1.0 : 1.0) * width * 0.18;
                double fishY = height * 0.29 + Math.Abs(chew) * 2.2;
                PathFigure fishBody = new PathFigure();
                fishBody.StartPoint = new Point(fishX - 10, fishY);
                fishBody.IsClosed = true;
                fishBody.IsFilled = true;
                fishBody.Segments.Add(new LineSegment(new Point(fishX - 3, fishY - 5), true));
                fishBody.Segments.Add(new LineSegment(new Point(fishX + 8, fishY - 3), true));
                fishBody.Segments.Add(new LineSegment(new Point(fishX + 11, fishY), true));
                fishBody.Segments.Add(new LineSegment(new Point(fishX + 8, fishY + 3), true));
                fishBody.Segments.Add(new LineSegment(new Point(fishX - 3, fishY + 5), true));
                PathFigure fishTail = new PathFigure();
                fishTail.StartPoint = new Point(fishX - 9, fishY);
                fishTail.Segments.Add(new LineSegment(new Point(fishX - 16, fishY - 5), true));
                fishTail.Segments.Add(new LineSegment(new Point(fishX - 16, fishY + 5), true));
                fishTail.Segments.Add(new LineSegment(new Point(fishX - 9, fishY), true));
                PathGeometry fishGeometry = new PathGeometry();
                fishGeometry.Figures.Add(fishBody);
                fishGeometry.Figures.Add(fishTail);
                fishGeometry.Freeze();
                _snackFishPath.Data = fishGeometry;
            }
            else
            {
                _snackFishPath.Data = Geometry.Empty;
            }

            double emitCooldownMs = _isWalking ? 220.0 : 125.0;
            if ((showHair || pointerNearTail || showTailSparkle || _currentAction == "star_orbit" || _currentAction == "cheer_jump" ||
                _currentAction == "happy_pet" || _currentAction == "tail_swish" || _currentAction == "snack_eat") &&
                (now - _lastEffectEmitUtc).TotalMilliseconds > emitCooldownMs)
            {
                Color c;
                double emitX;
                double emitY;
                double emitVx = (double)_rng.Next(-18, 19);
                double emitVy = -10.0 - _rng.NextDouble() * 14.0;
                if (showHair)
                {
                    c = Color.FromArgb(215, 232, 165, 255);
                    emitX = width * (_rng.NextDouble() < 0.5 ? 0.18 : 0.82);
                    emitY = height * (0.24 + _rng.NextDouble() * 0.40);
                    emitVy = 6.0 + _rng.NextDouble() * 8.0;
                }
                else if (showHeadAura)
                {
                    c = Color.FromArgb(225, 255, 224, 155);
                    emitX = width * (0.36 + _rng.NextDouble() * 0.28);
                    emitY = height * (0.08 + _rng.NextDouble() * 0.08);
                    emitVy = -14.0 - _rng.NextDouble() * 12.0;
                }
                else if (pointerNearTail || showTailSparkle)
                {
                    c = Color.FromArgb(210, 156, 195, 255);
                    emitX = pointerNearTail ? pointer.X : (width * 0.5 + tailSide * width * (0.28 + _rng.NextDouble() * 0.10));
                    emitY = pointerNearTail ? pointer.Y : (height * (0.74 + _rng.NextDouble() * 0.12));
                    emitVx = tailSide * (8.0 + _rng.NextDouble() * 12.0);
                    emitVy = -8.0 - _rng.NextDouble() * 10.0;
                }
                else
                {
                    c = Color.FromArgb(220, 255, 228, 162);
                    emitX = centerX + _rng.NextDouble() * 28.0 - 14.0;
                    emitY = height * (0.35 + _rng.NextDouble() * 0.25);
                }
                SpawnEffectParticle(emitX, emitY, c, 2.2 + _rng.NextDouble() * 1.8, emitVx, emitVy, 0.85);
                _lastEffectEmitUtc = now;
            }

            for (int i = 0; i < _effectParticles.Count; i++)
            {
                EffectParticle particle = _effectParticles[i];
                if (!particle.Active) continue;
                particle.Age += dtSec;
                if (particle.Age >= particle.Lifetime)
                {
                    particle.Active = false;
                    particle.Shape.Visibility = Visibility.Collapsed;
                    continue;
                }
                particle.X += particle.VelocityX * dtSec;
                particle.Y += particle.VelocityY * dtSec;
                particle.VelocityY += 7.0 * dtSec;
                particle.Shape.Opacity = Math.Max(0.0, 1.0 - particle.Age / particle.Lifetime);
                Canvas.SetLeft(particle.Shape, particle.X - particle.Shape.Width * 0.5);
                Canvas.SetTop(particle.Shape, particle.Y - particle.Shape.Height * 0.5);
            }
        }

        private Button MakeSmallButton(string text)
        {
            Button b = new Button();
            b.Content = text;
            b.Padding = new Thickness(9, 3, 9, 3);
            b.MinHeight = 22;
            b.FontSize = 11;
            b.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            b.FontWeight = FontWeights.SemiBold;
            b.Foreground = new SolidColorBrush(Color.FromRgb(242, 238, 255));
            b.Background = new SolidColorBrush(Color.FromArgb(175, 110, 90, 228));
            b.BorderBrush = new SolidColorBrush(Color.FromArgb(190, 172, 154, 255));
            b.BorderThickness = new Thickness(1);
            b.Cursor = Cursors.Hand;

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;

            Trigger hoverTr = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTr.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromArgb(235, 134, 112, 252)), "bd"));
            tpl.Triggers.Add(hoverTr);

            Trigger disTr = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disTr.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromArgb(95, 86, 76, 138)), "bd"));
            disTr.Setters.Add(new Setter(UIElement.OpacityProperty, 0.72, "bd"));
            tpl.Triggers.Add(disTr);

            b.Template = tpl;
            return b;
        }

        private void StopWalkAndAnchorHere()
        {
            if (_isWalking)
            {
                _isWalking = false;
                _walkCurSpeed = 0.0;
                SyncMemoryOffsetFromCurrentPosition();
            }
        }

        private void PauseWalkForHover()
        {
            if (_isWalking && !_isDragging && !_isFalling)
            {
                _walkPausedByHover = true;
                StopWalkAndAnchorHere();
                TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, null, 0, true);
            }
        }

        private void EnsureWindowInsideWorkArea()
        {
            bool vis;
            Rect area = GetAnchorContainerDip(out vis);
            if (!vis) return;
            UpdateLayout();
            double winW = ActualWidth > 10 ? ActualWidth : (_petHost.Width + 28);
            double winH = ActualHeight > 10 ? ActualHeight : (_petHost.Height + 24);
            double minL = area.Left + 8;
            double maxL = Math.Max(minL, area.Right - winW - 8);
            double minT = area.Top + 8;
            double maxT = Math.Max(minT, area.Bottom - winH - 8);
            double clampedL = Math.Round(Math.Max(minL, Math.Min(maxL, Left)));
            double clampedT = Math.Round(Math.Max(minT, Math.Min(maxT, Top)));
            if (Math.Abs(clampedL - Left) > 1.0 || Math.Abs(clampedT - Top) > 1.0)
            {
                Left = clampedL;
                Top = clampedT;
            }
            SyncMemoryOffsetFromCurrentPosition();
        }

        private void ToggleQuotaCard()
        {
            MarkUserInteraction();
            if (_quotaCard.Visibility == Visibility.Visible)
            {
                _quotaCard.Visibility = Visibility.Collapsed;
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate
                {
                    SyncMemoryOffsetFromCurrentPosition();
                }));
            }
            else
            {
                StopWalkAndAnchorHere();
                if (_currentAction == "walk")
                {
                    TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, null, 0, true);
                }
                RenderQuotaCard();
                _quotaCard.Visibility = Visibility.Visible;
                if (_lastSnapshot == null) TriggerAsyncQuotaRefresh(false);
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate
                {
                    EnsureWindowInsideWorkArea();
                }));
            }
        }

        private double GetTargetSpriteHeight()
        {
            double w = Math.Max(90, Math.Min(360, _cfg.WidthPx));
            return Math.Round(w * 1.62);
        }

        private double GetActionVisualHeightScale(string act)
        {
            // Portrait-backed actions share the exact standing height; legacy sheets retain their visual tuning.
            if (act == "tsundere") return 1.05;
            if (act == "greeting") return 1.03;
            if (act == "sleep") return 0.90;
            return 1.0;
        }

        private void ApplyPetVisualConfig()
        {
            double targetH = GetTargetSpriteHeight();
            double boxW = Math.Round(targetH * 0.72);
            _petHost.Width = boxW;
            _petHost.Height = targetH;
            _petTailImage.MaxWidth = boxW;
            _petTailImage.MaxHeight = targetH * 1.08;
            _petTailImage.Height = Math.Round(targetH * GetActionVisualHeightScale(_currentAction));
            _petPrevImage.MaxWidth = boxW;
            _petPrevImage.MaxHeight = targetH * 1.08;
            _petImage.MaxWidth = boxW;
            _petImage.MaxHeight = targetH * 1.08;
            _petImage.Height = Math.Round(targetH * GetActionVisualHeightScale(_currentAction));
            Topmost = _cfg.AlwaysOnTop;

            if (_cfg.DisplayMode == "hidden")
            {
                if (IsVisible) Hide();
            }
            else
            {
                UpdateAnchorPosition(true);
            }
        }

        private void StartSettleMotion(double durationSec, double ampY, double squash)
        {
            _settleElapsedSec = 0.0;
            _settleDurationSec = durationSec;
            _settleAmpY = ampY;
            _settleSquash = squash;
        }

        private void ShowBubble(string text, int durationMs)
        {
            if (string.IsNullOrEmpty(text)) return;
            _bubbleText.Text = text;
            _bubbleBorder.Visibility = Visibility.Visible;
            _bubbleHideUtc = DateTime.UtcNow.AddMilliseconds(durationMs > 0 ? durationMs : 3600);
        }

        private bool TransitionAction(
            string rawAction,
            int priority,
            int playCycles,
            bool loopForever,
            string bubbleText,
            int bubbleMs,
            bool forceInterrupt)
        {
            string act = NormalizeActionName(rawAction);
            if (!_anims.ContainsKey(act)) act = "idle";

            // State-lock / anti-flicker priority gate
            if (!forceInterrupt && priority < _currentPriority)
            {
                return false;
            }

            string prevAction = _currentAction;
            bool sameAction = (prevAction == act);

            // Capture current frame into cross-fade ghost layer before swapping actions
            if (!sameAction && _petImage != null && _petImage.Source != null)
            {
                _petPrevImage.Source = _petImage.Source;
                _petPrevImage.Height = _petImage.Height;
                _petPrevFlipScale.ScaleX = _petFlipScale.ScaleX;
                _petPrevImage.Opacity = 1.0;
                _petImage.Opacity = 0.0;
                _blendElapsedSec = 0.0;
                // Slightly longer, silkier dissolve when stopping from walk into standing portrait
                _blendDurationSec = (prevAction == "walk" && act == "idle") ? 0.30 : 0.22;
            }

            if (act != "walk")
            {
                _isWalking = false;
                _walkCurSpeed = 0.0;
                _petFlipScale.ScaleX = 1.0;
            }

            _currentAction = act;
            _currentPriority = priority;
            _loopForever = loopForever;
            _targetCycles = playCycles;
            _cyclesCompleted = 0;
            _actionElapsedSec = 0.0;
            _actionDurationSec = GetProgrammaticActionDuration(act);
            if (_actionDurationSec > 0.0)
            {
                _loopForever = true;
                _targetCycles = 0;
            }

            if (_petImage != null)
            {
                double targetH = GetTargetSpriteHeight();
                _petImage.Height = Math.Round(targetH * GetActionVisualHeightScale(act));
            }

            if (!sameAction)
            {
                // Add subtle physical follow-through so action transitions feel alive and connected
                if (prevAction == "walk" && act == "idle")
                {
                    StartSettleMotion(0.38, 3.2, -0.024); // gentle step-plant settle into standing
                }
                else if (act == "happy_pet" || act == "greeting")
                {
                    StartSettleMotion(0.36, -6.5, 0.030); // joyful light hop
                }
                else if (act == "tsundere")
                {
                    StartSettleMotion(0.30, -3.5, 0.022); // crisp huff pop
                }
                else if (act == "walk")
                {
                    StartSettleMotion(0.28, -2.5, 0.015); // light push-off into stride
                }
                else if (act == "idle")
                {
                    StartSettleMotion(0.32, 2.0, -0.014); // calm settle
                }
            }

            if (!sameAction || forceInterrupt)
            {
                _frameIndex = 0;
                _frameAccumMs = 0.0;
                _sleepDozePhase = false;
                _sleepDozeDir = -1;
                ApplyCurrentFrameImage();
            }

            if (act == "sleep")
            {
                _cfg.Sleeping = true;
                _nextSleepDreamUtc = DateTime.UtcNow.AddSeconds(55 + _rng.Next(50));
            }
            else if (_cfg.Sleeping && act != "dragged")
            {
                _cfg.Sleeping = false;
            }

            if (!string.IsNullOrEmpty(bubbleText))
            {
                ShowBubble(bubbleText, bubbleMs);
            }
            return true;
        }

        private void ApplyCurrentFrameImage()
        {
            SpriteAnimation anim;
            if (!_anims.TryGetValue(_currentAction, out anim))
            {
                if (!_anims.TryGetValue("idle", out anim)) return;
            }
            if (anim.Frames == null || anim.Frames.Length == 0) return;
            int idx = _frameIndex % anim.Frames.Length;
            _petImage.Source = anim.Frames[idx];
        }

        private void OnRenderFrame(object sender, EventArgs e)
        {
            if (!IsVisible) return;
            DateTime now = DateTime.UtcNow;
            double dtSec = (now - _lastRenderUtc).TotalSeconds;
            if (dtSec < 0) dtSec = 0;
            if (dtSec > 0.08) dtSec = 0.08;
            _lastRenderUtc = now;

            // 1. Bubble auto-hide
            if (_bubbleHideUtc != DateTime.MinValue && now >= _bubbleHideUtc)
            {
                _bubbleBorder.Visibility = Visibility.Collapsed;
                _bubbleHideUtc = DateTime.MinValue;
            }

            // 2. Smooth cross-fade dissolve between previous and current action layers
            if (_blendElapsedSec < _blendDurationSec)
            {
                _blendElapsedSec += dtSec;
                double t = Math.Max(0.0, Math.Min(1.0, _blendElapsedSec / _blendDurationSec));
                double smooth = t * t * (3.0 - 2.0 * t);
                _petImage.Opacity = smooth;
                _petPrevImage.Opacity = 1.0 - smooth;
                if (t >= 1.0)
                {
                    _petImage.Opacity = 1.0;
                    _petPrevImage.Opacity = 0.0;
                    _petPrevImage.Source = null;
                }
            }

            if (_actionDurationSec > 0.0)
            {
                _actionElapsedSec += dtSec;
                if (_actionElapsedSec >= _actionDurationSec)
                {
                    TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, null, 0, true);
                }
            }

            // 2b. Living breath + settle squash/stretch + gentle mouse-gaze lean (feet stay anchored at bottom)
            _breathPhase += dtSec;
            double scaleY = 1.0;
            double scaleX = 1.0;
            double transY = 0.0;

            if (_currentAction == "idle" && !_isDragging && !_isFalling)
            {
                double b = Math.Sin(_breathPhase * 1.55); // gentle 4-second breathing cycle
                scaleY += b * 0.0085;
                scaleX -= b * 0.004;
            }
            else if (_currentAction == "sleep" && _sleepDozePhase && !_isDragging && !_isFalling)
            {
                double b = Math.Sin(_breathPhase * 1.25); // slow calm 5-second sleeping breath
                scaleY += b * 0.011;
                scaleX -= b * 0.005;
            }

            double targetRot = _hoverLeanTargetDeg;
            double actionT = _actionDurationSec > 0.0 ? _actionElapsedSec / _actionDurationSec : 0.0;
            if (_currentAction == "happy_pet")
            {
                double rub = Math.Sin(_actionElapsedSec * 8.0);
                targetRot = 4.0 + rub * 1.4;
                transY += Math.Abs(rub) * 1.1;
                scaleY -= Math.Max(0.0, rub) * 0.018;
                scaleX += Math.Max(0.0, rub) * 0.009;
            }
            else if (_currentAction == "hair_breeze")
            {
                targetRot = 3.2 + Math.Sin(_actionElapsedSec * 2.7) * 1.8;
                transY -= Math.Sin(_actionElapsedSec * 2.2) * 2.0;
            }
            else if (_currentAction == "star_orbit")
            {
                transY -= 3.0 + Math.Sin(_actionElapsedSec * 4.5) * 2.0;
                scaleY += Math.Sin(_actionElapsedSec * 4.5) * 0.006;
            }
            else if (_currentAction == "tail_swish")
            {
                targetRot = Math.Sin(_actionElapsedSec * 7.0) * 2.2;
                transY -= Math.Max(0.0, Math.Sin(_actionElapsedSec * 6.0)) * 4.0;
            }
            else if (_currentAction == "stretch")
            {
                double stretch = Math.Sin(Math.Max(0.0, Math.Min(1.0, actionT)) * Math.PI);
                scaleY += stretch * 0.045;
                scaleX -= stretch * 0.018;
                transY -= stretch * 2.0;
            }
            else if (_currentAction == "cheer_jump")
            {
                double jump = Math.Max(0.0, Math.Sin(Math.Max(0.0, actionT) * Math.PI * 6.0));
                transY -= jump * 16.0;
                scaleY -= jump * 0.022;
                scaleX += jump * 0.012;
            }
            else if (_currentAction == "snack_eat")
            {
                double chew = Math.Sin(_actionElapsedSec * 10.0);
                transY += Math.Abs(chew) * 0.8;
                scaleY -= Math.Max(0.0, chew) * 0.008;
            }
            else if (_currentAction == "curious_tilt")
            {
                double toward = _petHost.ActualWidth > 1 ? (_lastPointerLocal.X / _petHost.ActualWidth - 0.5) : 0.0;
                targetRot = Math.Max(-5.5, Math.Min(5.5, toward * 11.0));
            }

            if (_settleElapsedSec < _settleDurationSec)
            {
                _settleElapsedSec += dtSec;
                double st = Math.Max(0.0, Math.Min(1.0, _settleElapsedSec / _settleDurationSec));
                double env = Math.Sin(st * Math.PI) * (1.0 - 0.35 * st);
                transY += _settleAmpY * env;
                scaleY += _settleSquash * env;
                scaleX -= _settleSquash * 0.55 * env;
            }

            if (_isDragging)
            {
                targetRot = 0.0;
                transY = 0.0;
                scaleX = 1.0;
                scaleY = 1.0;
            }
            else if (_isWalking)
            {
                // Subtle clean forward lean + gentle in-phase vertical stride cadence (2 soft steps per 16-frame cycle)
                double speedRatio = _walkSpeedPxPerSec > 1.0 ? Math.Min(1.0, _walkCurSpeed / _walkSpeedPxPerSec) : 0.0;
                double strideDir = -_walkFacingSign; // faces left (+1) => lean -1.25 deg; faces right (-1) => lean +1.25 deg
                targetRot = strideDir * 1.25 * speedRatio;
                double cyclePhase = ((_frameIndex % 16) + (_frameAccumMs / 74.0)) / 16.0;
                transY -= Math.Abs(Math.Sin(cyclePhase * Math.PI * 2.0)) * 1.6 * speedRatio;
            }
            _hoverLeanCurrentDeg += (targetRot - _hoverLeanCurrentDeg) * Math.Min(1.0, dtSec * 10.0);

            _petPoseScale.ScaleX = scaleX;
            _petPoseScale.ScaleY = scaleY;
            _petPoseTranslate.Y = transY;
            _petPoseRotate.Angle = _hoverLeanCurrentDeg;
            UpdateInteractiveEffects(dtSec, now);

            // 2c. Hover attentive greeting (if mouse lingers over Gemini-chan for > 1.1s)
            if (_hoverEnterUtc != DateTime.MinValue && !_hoverGreetedThisVisit && !_isDragging && !_isWalking && _currentAction == "idle")
            {
                if ((now - _hoverEnterUtc).TotalSeconds >= 1.15 && (now - _lastHoverGreetUtc).TotalSeconds >= 16.0)
                {
                    _hoverGreetedThisVisit = true;
                    _lastHoverGreetUtc = now;
                    if (_cfg.ChatterEnabled && _quotaCard.Visibility != Visibility.Visible)
                    {
                        StartSettleMotion(0.30, -3.5, 0.018);
                        ShowBubble(PickRandom(LinesHoverGreet), 3600);
                    }
                }
            }

            // 3. Advance sprite frames at their authored cadence; walk stays at the manifest 80ms/frame.
            SpriteAnimation anim;
            if (_anims.TryGetValue(_currentAction, out anim) && anim.Frames != null && anim.Frames.Length > 1)
            {
                double baseDelayMs = (anim.DelaysMs != null && _frameIndex < anim.DelaysMs.Length) ? anim.DelaysMs[_frameIndex] : 100.0;
                if (_currentAction == "sleep" && _sleepDozePhase)
                {
                    baseDelayMs = 240.0; // slow gentle breathing sway in deep doze
                }
                else if (_currentAction == "walk" && _isWalking)
                {
                    // Keep constant natural cadence from manifest.json (no slow-motion drag near destination)
                    baseDelayMs = Math.Max(70.0, baseDelayMs);
                }

                _frameAccumMs += dtSec * 1000.0;
                if (_frameAccumMs >= baseDelayMs)
                {
                    // Prevent runaway catch-up after system stall while keeping remainder for smooth rhythm
                    if (_frameAccumMs > baseDelayMs * 2.5) _frameAccumMs = baseDelayMs;
                    _frameAccumMs -= baseDelayMs;
                    if (_currentAction == "sleep" && anim.Frames.Length >= 25)
                    {
                        // Play yawn/rub-eyes intro (frames 0..29) ONCE, then stay peacefully dozing (eyes closed, frames 23..29) until woken
                        int dozeStart = 23;
                        int dozeEnd = anim.Frames.Length - 1;
                        if (!_sleepDozePhase)
                        {
                            if (_frameIndex < dozeEnd)
                            {
                                _frameIndex++;
                            }
                            else
                            {
                                _sleepDozePhase = true;
                                _sleepDozeDir = -1;
                                _frameIndex = dozeEnd - 1;
                            }
                        }
                        else
                        {
                            _frameIndex += _sleepDozeDir;
                            if (_frameIndex <= dozeStart)
                            {
                                _frameIndex = dozeStart;
                                _sleepDozeDir = 1;
                            }
                            else if (_frameIndex >= dozeEnd)
                            {
                                _frameIndex = dozeEnd;
                                _sleepDozeDir = -1;
                            }
                        }
                        ApplyCurrentFrameImage();
                    }
                    else
                    {
                        _frameIndex++;
                        if (_frameIndex >= anim.Frames.Length)
                        {
                            _frameIndex = 0;
                            _cyclesCompleted++;
                            if (!_loopForever && _targetCycles > 0 && _cyclesCompleted >= _targetCycles)
                            {
                                // Smoothly cross-fade back to portrait idle after completing finite action cycles
                                TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, null, 0, true);
                                return;
                            }
                        }
                        ApplyCurrentFrameImage();
                    }
                }
            }

            // 4. Gravity fall animation after drop
            if (_isFalling && !_isDragging)
            {
                _fallVelocity += 1850.0 * dtSec;
                double nextTop = Top + _fallVelocity * dtSec;
                if (nextTop >= _fallTargetTop)
                {
                    Top = Math.Round(_fallTargetTop);
                    _isFalling = false;
                    _fallVelocity = 0.0;
                    SaveOffsetFromCurrentPosition();
                    TriggerLandingReaction();
                }
                else
                {
                    Top = Math.Round(nextTop);
                }
            }

            // 5. Smooth 2D patrol movement with ease-in startup & ease-out deceleration into standing
            if (_isWalking && !_isDragging && !_isFalling && _currentAction == "walk")
            {
                _walkElapsedSec += dtSec;
                double dx = _walkTargetLeft - Left;
                double dy = _walkTargetTop - Top;
                double dist = Math.Sqrt(dx * dx + dy * dy);

                // Brief 0.15s push-off and a decisive, short 14px settle; cruise remains 86 DIP/s.
                double accelFactor = Math.Min(1.0, _walkElapsedSec / 0.15);
                double decelFactor = dist < 14.0 ? Math.Max(0.35, dist / 14.0) : 1.0;
                double desiredSpeed = _walkSpeedPxPerSec * accelFactor * decelFactor;
                _walkCurSpeed += (desiredSpeed - _walkCurSpeed) * Math.Min(1.0, dtSec * 18.0);
                double step = Math.Max(0.0, _walkCurSpeed) * dtSec;

                if (dist <= step + 1.5)
                {
                    Left = Math.Round(_walkTargetLeft);
                    Top = Math.Round(_walkTargetTop);
                    _isWalking = false;
                    _walkCurSpeed = 0.0;
                    SyncMemoryOffsetFromCurrentPosition();
                    ScheduleNextAutoAction();
                    TriggerPostWalkPauseReaction();
                }
                else
                {
                    // Original walk faces left -> flip horizontally when walking right; lock facing near end to prevent jitter
                    if (dist > 24.0 && Math.Abs(dx) > 6.0)
                    {
                        _walkFacingSign = dx > 0 ? -1.0 : 1.0;
                        _petFlipScale.ScaleX = _walkFacingSign;
                    }
                    Left += (dx / dist) * step;
                    Top += (dy / dist) * step;
                }
            }
        }

        private Matrix GetFromDeviceMatrix()
        {
            PresentationSource src = PresentationSource.FromVisual(this);
            if (src != null && src.CompositionTarget != null)
            {
                return src.CompositionTarget.TransformFromDevice;
            }
            return Matrix.Identity;
        }

        private Rect GetAnchorContainerDip(out bool shouldBeVisible)
        {
            if (_cfg.DisplayMode == "hidden")
            {
                shouldBeVisible = false;
                return SystemParameters.WorkArea;
            }

            if (_cfg.DisplayMode == "antigravity")
            {
                NativeWin32.RECT r;
                bool isMin;
                if (NativeWin32.TryFindAntigravityRect(out r, out isMin))
                {
                    Matrix m = GetFromDeviceMatrix();
                    Point tl = m.Transform(new Point(r.Left, r.Top));
                    Point br = m.Transform(new Point(r.Right, r.Bottom));
                    _lastAnchorFound = true;
                    _lastAntigravityRect = string.Format("{0},{1},{2},{3}", r.Left, r.Top, r.Right, r.Bottom);
                    shouldBeVisible = true;
                    return new Rect(tl, br);
                }
                _lastAnchorFound = false;
                _lastAntigravityRect = isMin ? "minimized" : "not_found";
                shouldBeVisible = false;
                return SystemParameters.WorkArea;
            }

            _lastAnchorFound = true;
            _lastAntigravityRect = "desktop";
            shouldBeVisible = true;
            return SystemParameters.WorkArea;
        }

        private void UpdateAnchorPosition(bool force)
        {
            if (_isDragging || _isFalling || _potentialTap) return;

            bool shouldShow;
            Rect area = GetAnchorContainerDip(out shouldShow);

            if (!shouldShow)
            {
                if (IsVisible) Hide();
                return;
            }

            if (!IsVisible) Show();

            // While walking, translate with parent window delta if Antigravity window moves, without snapping back
            if (_isWalking)
            {
                if (_hasLastAnchorArea &&
                    (Math.Abs(area.Left - _lastAnchorArea.Left) > 1.0 || Math.Abs(area.Top - _lastAnchorArea.Top) > 1.0))
                {
                    double shiftX = area.Left - _lastAnchorArea.Left;
                    double shiftY = area.Top - _lastAnchorArea.Top;
                    Left = Math.Round(Left + shiftX);
                    Top = Math.Round(Top + shiftY);
                    _walkTargetLeft += shiftX;
                    _walkTargetTop += shiftY;
                }
                _lastAnchorArea = area;
                _hasLastAnchorArea = true;
                return;
            }

            _lastAnchorArea = area;
            _hasLastAnchorArea = true;

            double winW = ActualWidth > 10 ? ActualWidth : (_petHost.Width + 28);
            double winH = ActualHeight > 10 ? ActualHeight : (_petHost.Height + 24);

            double targetLeft;
            double targetTop;

            if (_cfg.Anchor == "top-left")
            {
                targetLeft = area.Left + _cfg.OffsetX;
                targetTop = area.Top + _cfg.OffsetY;
            }
            else if (_cfg.Anchor == "bottom-left")
            {
                targetLeft = area.Left + _cfg.OffsetX;
                targetTop = area.Bottom - winH - _cfg.OffsetY;
            }
            else if (_cfg.Anchor == "bottom-right")
            {
                targetLeft = area.Right - winW - _cfg.OffsetX;
                targetTop = area.Bottom - winH - _cfg.OffsetY;
            }
            else
            {
                targetLeft = area.Right - winW - _cfg.OffsetX;
                targetTop = area.Top + _cfg.OffsetY;
            }

            double vLeft = SystemParameters.VirtualScreenLeft - 20;
            double vTop = SystemParameters.VirtualScreenTop - 10;
            double vRight = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 60;
            double vBottom = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 60;
            targetLeft = Math.Round(Math.Max(vLeft, Math.Min(vRight, targetLeft)));
            targetTop = Math.Round(Math.Max(vTop, Math.Min(vBottom, targetTop)));

            if (force || Math.Abs(Left - targetLeft) > 1.5 || Math.Abs(Top - targetTop) > 1.5)
            {
                Left = targetLeft;
                Top = targetTop;
            }
            WriteRuntimeDiagnostics(force);
        }

        private void MarkUserInteraction()
        {
            _lastInteractionUtc = DateTime.UtcNow;
            ScheduleNextAutoAction();
        }

        private void ScheduleNextAutoAction()
        {
            if (_cfg.PatrolEnabled && !_cfg.Pinned)
            {
                // Lively walk-and-pause cadence: short 4 ~ 10s rest, then stroll again or play an action
                _nextAutoActionUtc = DateTime.UtcNow.AddSeconds(4 + _rng.Next(7));
            }
            else
            {
                // Quiet standing mode when patrol is off: occasional gentle chatter/action every 90 ~ 180s
                _nextAutoActionUtc = DateTime.UtcNow.AddSeconds(90 + _rng.Next(91));
            }
        }

        private bool IsNightSleepTime()
        {
            DateTime local = DateTime.Now;
            int mins = local.Hour * 60 + local.Minute;
            return (mins >= 23 * 60 + 30) || (mins < 6 * 60 + 30);
        }

        private void WakeFromSleep()
        {
            _cfg.Sleeping = false;
            _nightWakeGraceUntilUtc = DateTime.UtcNow.AddMinutes(10);
            MarkUserInteraction();
            PersistPetConfigPatch();
            string wakeAct = _rng.NextDouble() < 0.70 ? "tsundere" : "idle";
            int cycles = wakeAct == "tsundere" ? 1 : 0;
            bool loop = (wakeAct == "idle");
            TransitionAction(wakeAct, PRI_TAP_INTERACT, cycles, loop, PickRandom(LinesWakeUp), 3800, true);
        }

        private void TriggerSingleTapOrPet(double relY)
        {
            MarkUserInteraction();
            if (_currentAction == "sleep" || _cfg.Sleeping)
            {
                WakeFromSleep();
                return;
            }

            // Body-part-aware tap reactions (ears/head vs cheek vs tail/skirt)
            if (relY >= 0 && relY < 0.25)
            {
                // Cat ears / head pat
                TransitionAction("happy_pet", PRI_TAP_INTERACT, 1, false, PickRandom(LinesHeadEar), 3800, true);
            }
            else if (relY >= 0.25 && relY < 0.46)
            {
                // Cheek poke: 65% happy/playful, 35% tsundere
                if (_rng.NextDouble() < 0.65)
                    TransitionAction("happy_pet", PRI_TAP_INTERACT, 1, false, PickRandom(LinesPokeCheek), 3800, true);
                else
                    TransitionAction("tsundere", PRI_TAP_INTERACT, 1, false, PickRandom(LinesPokeCheek), 3800, true);
            }
            else if (relY >= 0.46)
            {
                // Skirt / tail / lower body: 65% tsundere, 35% greeting wave
                if (_rng.NextDouble() < 0.65)
                    TransitionAction("tsundere", PRI_TAP_INTERACT, 1, false, PickRandom(LinesPokeTailBody), 3800, true);
                else
                    TransitionAction("greeting", PRI_TAP_INTERACT, 1, false, PickRandom(LinesPokeTailBody), 3800, true);
            }
            else
            {
                // Generic pet fallback (e.g. head rub)
                if (_rng.NextDouble() < 0.80)
                    TransitionAction("happy_pet", PRI_TAP_INTERACT, 1, false, PickRandom(LinesHappyPet), 3800, true);
                else
                    TransitionAction("greeting", PRI_TAP_INTERACT, 1, false, PickRandom(LinesGreetingGeneral), 3800, true);
            }
        }

        private void TriggerDoubleClickCheer()
        {
            MarkUserInteraction();
            if (_currentAction == "sleep" || _cfg.Sleeping)
            {
                WakeFromSleep();
                return;
            }
            string act = _rng.NextDouble() < 0.70 ? "cheer_jump" : "star_orbit";
            TransitionAction(act, PRI_TAP_INTERACT, 1, false, PickRandom(LinesDoubleClick), 4200, true);
            StartSettleMotion(0.42, -9.5, 0.040);
        }

        private void TriggerFeedFish()
        {
            MarkUserInteraction();
            if (_currentAction == "sleep" || _cfg.Sleeping)
            {
                _cfg.Sleeping = false;
                _nightWakeGraceUntilUtc = DateTime.UtcNow.AddMinutes(10);
                PersistPetConfigPatch();
            }
            TransitionAction("snack_eat", PRI_TAP_INTERACT, 1, false, PickRandom(LinesFeedFish), 4200, true);
            StartSettleMotion(0.40, -8.5, 0.036);
        }

        private void TriggerHairBreeze()
        {
            WakeForSpecialInteraction();
            MarkUserInteraction();
            TransitionAction("hair_breeze", PRI_TAP_INTERACT, 1, false, PickRandom(LinesHairInteract), 3900, true);
        }

        private void TriggerTailSwish(bool stroked)
        {
            WakeForSpecialInteraction();
            MarkUserInteraction();
            string line = stroked ? "顺毛好舒服，尾巴都开心地摇起来啦～" : PickRandom(LinesTailInteract);
            TransitionAction(stroked ? "happy_pet" : "tail_swish", PRI_TAP_INTERACT, 1, false, line, 3900, true);
        }

        private void TriggerStarCollection(int index)
        {
            WakeForSpecialInteraction();
            MarkUserInteraction();
            Point center = index >= 0 && index < _orbitStarCenters.Length
                ? _orbitStarCenters[index]
                : new Point(_petHost.ActualWidth * 0.5, _petHost.ActualHeight * 0.35);
            for (int i = 0; i < 12; i++)
            {
                double angle = Math.PI * 2.0 * i / 12.0;
                double speed = 26.0 + _rng.NextDouble() * 28.0;
                SpawnEffectParticle(center.X, center.Y, Color.FromArgb(240, 255, 227, 151),
                    3.0 + _rng.NextDouble() * 2.5, Math.Cos(angle) * speed,
                    Math.Sin(angle) * speed, 0.95);
            }
            TransitionAction("star_orbit", PRI_TAP_INTERACT, 1, false, PickRandom(LinesStarInteract), 4000, true);
        }

        private void WakeForSpecialInteraction()
        {
            if (_currentAction == "sleep" || _cfg.Sleeping)
            {
                _cfg.Sleeping = false;
                _nightWakeGraceUntilUtc = DateTime.UtcNow.AddMinutes(10);
                PersistPetConfigPatch();
            }
        }

        private void TriggerRapidPokeReaction()
        {
            MarkUserInteraction();
            // 75% tsundere, 25% sigh
            if (_rng.NextDouble() < 0.75)
            {
                TransitionAction("tsundere", PRI_POKE_ANGRY, 1, false, PickRandom(LinesTsundere), 4000, true);
            }
            else
            {
                TransitionAction("sigh", PRI_POKE_ANGRY, 1, false, PickRandom(LinesSigh), 4000, true);
            }
        }

        private void TriggerLandingReaction()
        {
            MarkUserInteraction();
            double roll = _rng.NextDouble();
            if (roll < 0.55)
            {
                TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, _cfg.ChatterEnabled ? "好啦，就站在这里陪你~" : null, 3200, true);
            }
            else if (roll < 0.80)
            {
                TransitionAction("tsundere", PRI_TAP_INTERACT, 1, false, "哼，下次要搬家提前打声招呼嘛！", 3600, true);
            }
            else
            {
                TransitionAction("happy_pet", PRI_TAP_INTERACT, 1, false, "新位置视野超棒呢✨", 3600, true);
            }
        }

        private void TriggerPostWalkPauseReaction()
        {
            // Smoothly step-settle into portrait standing or play 1 brief lively action before next stroll
            double roll = _rng.NextDouble();
            if (roll < 0.55)
            {
                string line = (_cfg.ChatterEnabled && _rng.NextDouble() < 0.50) ? PickRandom(LinesIdleChat) : null;
                TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, line, 3600, true);
            }
            else if (roll < 0.72)
            {
                TransitionAction("greeting", PRI_AUTONOMOUS, 1, false, _cfg.ChatterEnabled ? PickRandom(LinesGreetingGeneral) : null, 3600, true);
            }
            else if (roll < 0.87)
            {
                string[] pauseActions = new string[] { "hair_breeze", "star_orbit", "tail_swish", "stretch", "curious_tilt" };
                string pauseAction = pauseActions[_rng.Next(pauseActions.Length)];
                TransitionAction(pauseAction, PRI_AUTONOMOUS, 1, false, _cfg.ChatterEnabled ? PickRandom(LinesIdleChat) : null, 3600, true);
            }
            else if (roll < 0.96)
            {
                TransitionAction("tsundere", PRI_AUTONOMOUS, 1, false, _cfg.ChatterEnabled ? PickRandom(LinesTsundere) : null, 3600, true);
            }
            else
            {
                TransitionAction("idle_breathe", PRI_AUTONOMOUS, 1, false, _cfg.ChatterEnabled ? PickRandom(LinesIdleChat) : null, 3600, true);
            }
        }

        private bool StartAutonomousPatrol(bool userTriggered)
        {
            if (!userTriggered && (!_cfg.PatrolEnabled || _cfg.Pinned)) return false;
            if (_isDragging || _isFalling) return false;
            bool vis;
            Rect area = GetAnchorContainerDip(out vis);
            if (!vis) return false;

            double winW = ActualWidth > 10 ? ActualWidth : (_petHost.Width + 28);
            double winH = ActualHeight > 10 ? ActualHeight : (_petHost.Height + 24);
            double minLeft = area.Left + 18;
            double maxLeft = Math.Max(minLeft, area.Right - winW - 18);
            double minTop = area.Top + 24;
            double maxTop = Math.Max(minTop, area.Bottom - winH - 16);
            if ((maxLeft - minLeft) < 120 && (maxTop - minTop) < 100) return false;

            // Pick a 2D roaming destination across the whole visible work area / window
            double bestX = Left;
            double bestY = Top;
            double bestDist = 0;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                double candX = minLeft + _rng.NextDouble() * (maxLeft - minLeft);
                double candY = minTop + _rng.NextDouble() * (maxTop - minTop);
                double dx = candX - Left;
                double dy = candY - Top;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d >= 220.0 && d <= 680.0)
                {
                    bestX = candX;
                    bestY = candY;
                    bestDist = d;
                    break;
                }
                if (d > bestDist)
                {
                    bestX = candX;
                    bestY = candY;
                    bestDist = d;
                }
            }

            if (bestDist < 100.0) return false;

            // Clamp excessive single-leg distance so each stroll lasts a lively 4 ~ 8 seconds
            if (bestDist > 680.0)
            {
                double ratio = 560.0 / bestDist;
                bestX = Math.Max(minLeft, Math.Min(maxLeft, Left + (bestX - Left) * ratio));
                bestY = Math.Max(minTop, Math.Min(maxTop, Top + (bestY - Top) * ratio));
            }

            string line = (userTriggered || (_cfg.ChatterEnabled && _rng.NextDouble() < 0.65))
                ? PickContextualWalkLine(bestX, bestY, area)
                : null;
            int pri = userTriggered ? PRI_TAP_INTERACT : PRI_AUTONOMOUS;
            if (!TransitionAction("walk", pri, 0, true, line, 3600, userTriggered))
            {
                return false;
            }

            _walkTargetLeft = Math.Round(bestX);
            _walkTargetTop = Math.Round(bestY);
            _walkElapsedSec = 0.0;
            _walkCurSpeed = 0.0;
            _walkPausedByHover = false;
            double initDx = _walkTargetLeft - Left;
            _walkFacingSign = initDx > 4.0 ? -1.0 : 1.0;
            _petFlipScale.ScaleX = _walkFacingSign;
            _isWalking = true;
            return true;
        }

        private void OnPetAuxMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Middle)
            {
                StopWalkAndAnchorHere();
                TriggerFeedFish();
                e.Handled = true;
            }
        }

        private void OnPetRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            StopWalkAndAnchorHere();
            if (_currentAction == "walk")
            {
                TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, null, 0, true);
            }
            e.Handled = true;
        }

        private void OnPetMouseDown(object sender, MouseButtonEventArgs e)
        {
            Point clickLocal = e.GetPosition(_petHost);
            int starIndex = FindOrbitStar(clickLocal);
            if (starIndex >= 0)
            {
                StopWalkAndAnchorHere();
                TriggerStarCollection(starIndex);
                e.Handled = true;
                return;
            }
            StopWalkAndAnchorHere();
            _walkPausedByHover = false;
            _potentialTap = true;
            _isDragging = false;
            _isFalling = false;
            _mouseDownUtc = DateTime.UtcNow;
            _mouseDownLocal = e.GetPosition(_petHost);
            _dragStartScreen = NativeWin32.GetCursorScreenPos();
            _dragStartLeft = Left;
            _dragStartTop = Top;
            _dragLastX = _dragStartScreen.X;
            _dragLastDir = 0;
            _dragShakeCount = 0;
            _petHost.CaptureMouse();
            e.Handled = true;
        }

        private void OnPetMouseMove(object sender, MouseEventArgs e)
        {
            // Hover gaze tilt + Head-patting + Body cursor-tease detection
            if (!_potentialTap && !_isDragging)
            {
                if (_petHost.ActualHeight > 20 && _petHost.ActualWidth > 20)
                {
                    Point local = e.GetPosition(_petHost);
                    double u = local.X / _petHost.ActualWidth;
                    double v = local.Y / _petHost.ActualHeight;
                    DateTime now = DateTime.UtcNow;
                    _lastPointerLocal = local;

                    double tailSideMove = GetTailSideSign();
                    bool hairRegion = v >= 0.16 && v <= 0.64 && (u < 0.30 || u > 0.70);
                    bool tailRegion = v >= 0.65 && v <= 0.92 &&
                        (tailSideMove < 0.0 ? u < 0.48 : u > 0.52);
                    if (hairRegion)
                    {
                        if (_lastHairX >= 0)
                        {
                            double step = Math.Abs(local.X - _lastHairX);
                            if (step > 1.0 && step < 55.0) _hairInteractAccum += step;
                        }
                        _lastHairX = local.X;
                        _lastTailX = -1;
                        if ((now - _lastEffectEmitUtc).TotalMilliseconds > 120)
                        {
                            SpawnEffectParticle(local.X, local.Y, Color.FromArgb(210, 224, 159, 255),
                                2.5, (double)_rng.Next(-18, 19), -12.0, 0.78);
                            _lastEffectEmitUtc = now;
                        }
                        if (_hairInteractAccum > 68.0 && (now - _lastHairInteractUtc).TotalSeconds > 3.2)
                        {
                            _hairInteractAccum = 0.0;
                            _lastHairInteractUtc = now;
                            TriggerHairBreeze();
                        }
                        return;
                    }
                    if (tailRegion)
                    {
                        if (_lastTailX >= 0)
                        {
                            double step = Math.Abs(local.X - _lastTailX);
                            if (step > 1.0 && step < 55.0) _tailInteractAccum += step;
                        }
                        _lastTailX = local.X;
                        _lastHairX = -1;
                        if ((now - _lastEffectEmitUtc).TotalMilliseconds > 120)
                        {
                            SpawnEffectParticle(local.X, local.Y, Color.FromArgb(215, 164, 170, 255),
                                2.5, (double)_rng.Next(-16, 17), -10.0, 0.80);
                            _lastEffectEmitUtc = now;
                        }
                        if (_tailInteractAccum > 72.0 && (now - _lastTailInteractUtc).TotalSeconds > 3.2)
                        {
                            _tailInteractAccum = 0.0;
                            _lastTailInteractUtc = now;
                            TriggerTailSwish(true);
                        }
                        return;
                    }
                    _lastHairX = -1;
                    _lastTailX = -1;

                    // Subtle body lean toward cursor side when standing still
                    if (!_isWalking && _currentAction == "idle")
                    {
                        _hoverLeanTargetDeg = Math.Max(-2.8, Math.Min(2.8, (u - 0.5) * 5.6));
                    }

                    if (v >= 0 && v < 0.28)
                    {
                        // Head & cat-ear gentle rubbing
                        if (_lastHeadX >= 0)
                        {
                            double step = Math.Abs(local.X - _lastHeadX);
                            if (step > 1.0 && step < 48.0) _headPetAccum += step;
                        }
                        _lastHeadX = local.X;
                        _lastBodyX = -1;
                        if (_headPetAccum > 65.0 && (now - _lastHeadPetUtc).TotalSeconds > 3.5)
                        {
                            _headPetAccum = 0;
                            _lastHeadPetUtc = now;
                            TriggerSingleTapOrPet(-1.0);
                        }
                    }
                    else if (v >= 0.30 && v <= 0.85 && _currentAction != "sleep")
                    {
                        // Cursor teaser ("cat wand" wiggle across body; don't disturb while sleeping)
                        if (_lastBodyX >= 0)
                        {
                            double step = Math.Abs(local.X - _lastBodyX);
                            if (step > 2.0 && step < 60.0) _bodyTeaseAccum += step;
                        }
                        _lastBodyX = local.X;
                        _lastHeadX = -1;
                        _headPetAccum = Math.Max(0, _headPetAccum - 3.0);
                        if (_bodyTeaseAccum > 140.0 && (now - _lastBodyTeaseUtc).TotalSeconds > 5.0)
                        {
                            _bodyTeaseAccum = 0;
                            _lastBodyTeaseUtc = now;
                            MarkUserInteraction();
                            string act = _rng.NextDouble() < 0.55 ? "happy_pet" : "tsundere";
                            TransitionAction(act, PRI_TAP_INTERACT, 1, false, PickRandom(LinesTeaseCursor), 3800, true);
                        }
                    }
                    else
                    {
                        _lastHeadX = -1;
                        _lastBodyX = -1;
                        _headPetAccum = Math.Max(0, _headPetAccum - 4.0);
                        _bodyTeaseAccum = Math.Max(0, _bodyTeaseAccum - 4.0);
                    }
                }
                return;
            }

            if (e.LeftButton != MouseButtonState.Pressed) return;

            // Use Win32 GetCursorPos directly so moving the window NEVER creates a PointToScreen coordinate feedback oscillation!
            Point curScreen = NativeWin32.GetCursorScreenPos();
            Matrix m = GetFromDeviceMatrix();
            Vector deltaDip = new Vector(
                (curScreen.X - _dragStartScreen.X) * m.M11,
                (curScreen.Y - _dragStartScreen.Y) * m.M22);

            if (_potentialTap && !_cfg.Pinned && deltaDip.Length > 5.0)
            {
                _potentialTap = false;
                _isDragging = true;
                _isWalking = false;
                _isFalling = false;
                _settleElapsedSec = _settleDurationSec;
                _petHost.Cursor = Cursors.SizeAll;
                MarkUserInteraction();
                if (_cfg.Sleeping) _nightWakeGraceUntilUtc = DateTime.UtcNow.AddMinutes(10);
                TransitionAction("dragged", PRI_DRAGGED, 0, true, PickRandom(LinesDragged), 3600, true);
            }

            if (_isDragging)
            {
                Left = _dragStartLeft + deltaDip.X;
                Top = _dragStartTop + deltaDip.Y;

                // Detect rapid left-right shaking while picked up -> dizzy reaction!
                double dxMove = curScreen.X - _dragLastX;
                if (Math.Abs(dxMove) > 18.0)
                {
                    int dir = dxMove > 0 ? 1 : -1;
                    DateTime now = DateTime.UtcNow;
                    if (_dragLastDir != 0 && dir != _dragLastDir && (now - _dragLastShakeUtc).TotalSeconds < 0.65)
                    {
                        _dragShakeCount++;
                        if (_dragShakeCount >= 3 && (now - _lastDizzyUtc).TotalSeconds > 4.0)
                        {
                            _dragShakeCount = 0;
                            _lastDizzyUtc = now;
                            ShowBubble(PickRandom(LinesDizzyShake), 3800);
                        }
                    }
                    else if ((now - _dragLastShakeUtc).TotalSeconds >= 0.65)
                    {
                        _dragShakeCount = 1;
                    }
                    _dragLastDir = dir;
                    _dragLastShakeUtc = now;
                    _dragLastX = curScreen.X;
                }
            }
        }

        private void OnPetMouseUp(object sender, MouseButtonEventArgs e)
        {
            _petHost.ReleaseMouseCapture();
            _petHost.Cursor = Cursors.Hand;

            if (_isDragging)
            {
                _isDragging = false;
                bool vis;
                Rect area = GetAnchorContainerDip(out vis);
                double winH = ActualHeight > 10 ? ActualHeight : (_petHost.Height + 24);
                double bottomFloor = Math.Round(area.Bottom - winH - 12);

                if (_cfg.SnapToBottom && vis && Top < bottomFloor - 12)
                {
                    _isFalling = true;
                    _fallVelocity = 120.0;
                    _fallTargetTop = bottomFloor;
                    if (_cfg.Anchor == "top-right") _cfg.Anchor = "bottom-right";
                    else if (_cfg.Anchor == "top-left") _cfg.Anchor = "bottom-left";
                }
                else
                {
                    SaveOffsetFromCurrentPosition();
                    TriggerLandingReaction();
                }
            }
            else if (_potentialTap)
            {
                _potentialTap = false;
                if ((DateTime.UtcNow - _mouseDownUtc).TotalMilliseconds < 460)
                {
                    DateTime now = DateTime.UtcNow;
                    double relY = (_petHost.ActualHeight > 20) ? (_mouseDownLocal.Y / _petHost.ActualHeight) : 0.3;
                    double tapU = _mouseDownLocal.X / Math.Max(1.0, _petHost.ActualWidth);
                    double tailSideTap = GetTailSideSign();
                    bool hairTap = relY >= 0.16 && relY <= 0.64 && (tapU < 0.30 || tapU > 0.70);
                    bool tailTap = relY >= 0.65 && relY <= 0.92 &&
                        (tailSideTap < 0.0 ? tapU < 0.48 : tapU > 0.52);
                    if (hairTap || tailTap)
                    {
                        _recentTaps.Clear();
                        _lastSingleTapUtc = DateTime.MinValue;
                        if (hairTap) TriggerHairBreeze();
                        else TriggerTailSwish(false);
                    }
                    else
                    {
                        _recentTaps.RemoveAll(delegate(DateTime ts) { return (now - ts).TotalSeconds > 3.0; });
                        _recentTaps.Add(now);

                        if (_recentTaps.Count >= 5)
                        {
                            _recentTaps.Clear();
                            _lastSingleTapUtc = DateTime.MinValue;
                            TriggerRapidPokeReaction();
                        }
                        else if ((now - _lastSingleTapUtc).TotalMilliseconds < 380)
                        {
                            // Double-click cheer easter egg
                            _lastSingleTapUtc = DateTime.MinValue;
                            TriggerDoubleClickCheer();
                        }
                        else
                        {
                            _lastSingleTapUtc = now;
                            TriggerSingleTapOrPet(relY);
                        }
                    }
                }
                else if (_currentAction == "walk")
                {
                    TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, null, 0, true);
                }
            }
            e.Handled = true;
        }

        private void OnPetMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (_cfg.Pinned) return;
            int step = e.Delta > 0 ? 12 : -12;
            int nextW = Math.Max(90, Math.Min(360, _cfg.WidthPx + step));
            if (nextW != _cfg.WidthPx)
            {
                _cfg.WidthPx = nextW;
                ApplyPetVisualConfig();
                PersistPetConfigPatch();
            }
            e.Handled = true;
        }

        private void SyncMemoryOffsetFromCurrentPosition()
        {
            bool vis;
            Rect area = GetAnchorContainerDip(out vis);
            double winW = ActualWidth > 10 ? ActualWidth : (_petHost.Width + 28);
            double winH = ActualHeight > 10 ? ActualHeight : (_petHost.Height + 24);

            // Use bottom-left or bottom-right anchor based on horizontal half so the pet can be placed
            // at ANY vertical position (top, middle, or bottom) while keeping feet rock-steady when speech bubbles show/hide.
            double centerX = Left + winW * 0.5;
            bool isLeft = centerX < (area.Left + area.Width * 0.5);
            _cfg.Anchor = isLeft ? "bottom-left" : "bottom-right";

            int ox;
            int oy;
            if (_cfg.Anchor == "top-left")
            {
                ox = (int)Math.Round(Left - area.Left);
                oy = (int)Math.Round(Top - area.Top);
            }
            else if (_cfg.Anchor == "bottom-left")
            {
                ox = (int)Math.Round(Left - area.Left);
                oy = (int)Math.Round(area.Bottom - winH - Top);
            }
            else if (_cfg.Anchor == "bottom-right")
            {
                ox = (int)Math.Round(area.Right - winW - Left);
                oy = (int)Math.Round(area.Bottom - winH - Top);
            }
            else
            {
                ox = (int)Math.Round(area.Right - winW - Left);
                oy = (int)Math.Round(Top - area.Top);
            }

            _cfg.OffsetX = Math.Max(-400, Math.Min(4000, ox));
            _cfg.OffsetY = Math.Max(-400, Math.Min(4000, oy));
        }

        private void SaveOffsetFromCurrentPosition()
        {
            SyncMemoryOffsetFromCurrentPosition();
            PersistPetConfigPatch();
        }

        private void OnPetRightClick(object sender, MouseButtonEventArgs e)
        {
            StopWalkAndAnchorHere();
            if (_currentAction == "walk")
            {
                TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, null, 0, true);
            }
            ContextMenu menu = new ContextMenu();
            _contextMenuOpen = true;
            menu.Closed += delegate
            {
                _contextMenuOpen = false;
                _hoverHideTimer.Start();
            };

            MenuItem miQuota = new MenuItem { Header = _quotaCard.Visibility == Visibility.Visible ? "隐藏订阅额度 / 余额卡片" : "✦ 查看 Google AI 额度与 DeepSeek 余额" };
            miQuota.Click += delegate { ToggleQuotaCard(); };
            menu.Items.Add(miQuota);

            MenuItem miRefresh = new MenuItem { Header = "立即刷新官方额度与余额" };
            miRefresh.Click += delegate
            {
                StopWalkAndAnchorHere();
                RenderQuotaCard();
                _quotaCard.Visibility = Visibility.Visible;
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate { EnsureWindowInsideWorkArea(); }));
                TriggerAsyncQuotaRefresh(true);
            };
            menu.Items.Add(miRefresh);

            menu.Items.Add(new Separator());

            MenuItem miActions = new MenuItem { Header = "切换动作" };
            string[,] interactionActions = new string[,]
            {
                { "✨ 全身摸头享受 (happy_pet)", "happy_pet", "嘿嘿，摸头好舒服～耳朵都要软掉啦♪" },
                { "💜 星光拂发 (hair_breeze)", "hair_breeze", "星光顺着发梢飘起来啦，好舒服的微风～" },
                { "🌟 召唤星光 (star_orbit)", "star_orbit", "星星们，围着我转一圈吧！" },
                { "🐈 甩尾嬉戏 (tail_swish)", "tail_swish", "看我的蓝紫星光回旋尾！" },
                { "🌙 伸懒腰充电 (stretch)", "stretch", "伸展一下，星光能量重新充满啦～" },
                { "🎉 元气三连跳 (cheer_jump)", "cheer_jump", "一、二、三！好运星星发射！" },
                { "🐟 开心吃小鱼干 (snack_eat)", "snack_eat", "哇——是星光小鱼干！！超开心，咔嚓咔嚓♪" },
                { "👀 歪头好奇倾听 (curious_tilt)", "curious_tilt", "嗯？你刚才说什么有趣的事了吗？" },
                { "🚀 打招呼 (greeting)", "greeting", "哈喽～Gemini 娘随时听候差遣！" }
            };
            string[,] dailyActions = new string[,]
            {
                { "🐾 自主巡逻 (walk)", "walk", "哒哒哒～巡视一下桌面有没有藏着 Bug！" },
                { "🌙 待机陪伴 (idle)", "idle", "在做什么呀？我会一直在这儿陪你的。" },
                { "🫧 呼吸待机 (idle_breathe)", "idle_breathe", "慢慢呼吸，安静陪你工作～" },
                { "😤 傲娇抗议 (tsundere)", "tsundere", "哼，才不是在等你陪我玩呢！" },
                { "😮‍💨 无聊叹气 (sigh)", "sigh", "呼……别光顾着忙了，起来伸个懒腰吧。" },
                { "😱 被拎起来 (dragged)", "dragged", "哇啊——！好高好高，快放我下来！" },
                { "💤 打瞌睡 / 睡觉 (sleep)", "sleep", "哈啊……有点困了，我先打个小盹……" }
            };
            AddActionMenuGroup(miActions, "✦ 互动与星光动作", interactionActions);
            AddActionMenuGroup(miActions, "🌙 日常与情绪动作", dailyActions);
            menu.Items.Add(miActions);

            MenuItem miSize = new MenuItem { Header = "调整大小" };
            int[] sizeVals = new int[] { 125, 160, 195, 240 };
            string[] sizeLabels = new string[] { "80% (小巧 125px)", "100% (标准 160px)", "120% (舒适 195px)", "150% (大号 240px)" };
            for (int i = 0; i < sizeVals.Length; i++)
            {
                int sz = sizeVals[i];
                MenuItem sub = new MenuItem
                {
                    Header = sizeLabels[i],
                    IsChecked = Math.Abs(_cfg.WidthPx - sz) <= 10
                };
                sub.Click += delegate
                {
                    _cfg.WidthPx = sz;
                    ApplyPetVisualConfig();
                    PersistPetConfigPatch();
                };
                miSize.Items.Add(sub);
            }
            menu.Items.Add(miSize);

            menu.Items.Add(new Separator());

            MenuItem miPatrol = new MenuItem { Header = "自主巡逻散步", IsCheckable = true, IsChecked = _cfg.PatrolEnabled };
            miPatrol.Click += delegate
            {
                _cfg.PatrolEnabled = miPatrol.IsChecked;
                PersistPetConfigPatch();
                if (_cfg.PatrolEnabled)
                {
                    _cfg.Sleeping = false;
                    if (_cfg.Pinned)
                    {
                        ShowBubble("当前已锁定位置，先解锁才能到处散步哦~", 3400);
                    }
                    else if (!StartAutonomousPatrol(true))
                    {
                        ShowBubble("自主巡逻已开启，马上出发散步~", 3200);
                    }
                    ScheduleNextAutoAction();
                }
                else
                {
                    _isWalking = false;
                    TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, "好哒，我乖乖站在这儿陪你~", 3200, true);
                    ScheduleNextAutoAction();
                }
            };
            menu.Items.Add(miPatrol);

            MenuItem miGravity = new MenuItem { Header = "松手重力落回底部", IsCheckable = true, IsChecked = _cfg.SnapToBottom };
            miGravity.Click += delegate
            {
                _cfg.SnapToBottom = miGravity.IsChecked;
                PersistPetConfigPatch();
            };
            menu.Items.Add(miGravity);

            MenuItem miChatter = new MenuItem { Header = "随机气泡台词", IsCheckable = true, IsChecked = _cfg.ChatterEnabled };
            miChatter.Click += delegate
            {
                _cfg.ChatterEnabled = miChatter.IsChecked;
                PersistPetConfigPatch();
            };
            menu.Items.Add(miChatter);

            MenuItem miTop = new MenuItem { Header = "始终置顶", IsCheckable = true, IsChecked = _cfg.AlwaysOnTop };
            miTop.Click += delegate
            {
                _cfg.AlwaysOnTop = miTop.IsChecked;
                Topmost = _cfg.AlwaysOnTop;
                PersistPetConfigPatch();
            };
            menu.Items.Add(miTop);

            MenuItem miMode = new MenuItem
            {
                Header = _cfg.DisplayMode == "antigravity" ? "切换为：全局桌面底部巡逻" : "切换为：吸附 Antigravity 窗口"
            };
            miMode.Click += delegate
            {
                _cfg.DisplayMode = _cfg.DisplayMode == "antigravity" ? "desktop" : "antigravity";
                if (_cfg.DisplayMode == "desktop")
                {
                    _cfg.Anchor = "bottom-right";
                    _cfg.OffsetX = 32;
                    _cfg.OffsetY = 12;
                }
                PersistPetConfigPatch();
                ApplyPetVisualConfig();
                ShowBubble(_cfg.DisplayMode == "antigravity" ? "已切回吸附 Antigravity 窗口～" : "已切换到全局桌面任务栏上方自由巡逻～", 3600);
            };
            menu.Items.Add(miMode);

            MenuItem miPin = new MenuItem { Header = _cfg.Pinned ? "解锁拖拽与巡逻" : "锁定当前位置 (防误拖)" };
            miPin.Click += delegate
            {
                _cfg.Pinned = !_cfg.Pinned;
                if (_cfg.Pinned) _isWalking = false;
                PersistPetConfigPatch();
                ShowBubble(_cfg.Pinned ? "已锁定位置，拖不动我啦~" : "已解锁，可以拎我、滚轮缩放或让我巡逻哦~", 3400);
            };
            menu.Items.Add(miPin);

            menu.Items.Add(new Separator());

            MenuItem miQuit = new MenuItem { Header = "退出悬浮宠" };
            miQuit.Click += delegate { Application.Current.Shutdown(); };
            menu.Items.Add(miQuit);

            menu.IsOpen = true;
            e.Handled = true;
        }

        private void AddActionMenuGroup(MenuItem parent, string header, string[,] actions)
        {
            MenuItem group = new MenuItem { Header = header };
            for (int i = 0; i < actions.GetLength(0); i++)
            {
                string act = actions[i, 1];
                string line = actions[i, 2];
                MenuItem item = new MenuItem { Header = actions[i, 0] };
                item.Click += delegate { RunMenuAction(act, line); };
                group.Items.Add(item);
            }
            parent.Items.Add(group);
        }

        private void RunMenuAction(string act, string line)
        {
            MarkUserInteraction();
            if (act == "walk")
            {
                _cfg.Sleeping = false;
                if (!StartAutonomousPatrol(true))
                    TransitionAction("walk", PRI_TAP_INTERACT, 2, false, line, 3600, true);
            }
            else if (act == "sleep")
            {
                _isWalking = false;
                _cfg.Sleeping = true;
                PersistPetConfigPatch();
                TransitionAction("sleep", PRI_IDLE_SLEEP, 0, true, line, 3600, true);
            }
            else if (act == "idle")
            {
                _isWalking = false;
                _cfg.Sleeping = false;
                PersistPetConfigPatch();
                TransitionAction(_anims.ContainsKey("idle_breathe") ? "idle_breathe" : "idle",
                    PRI_TAP_INTERACT, _anims.ContainsKey("idle_breathe") ? 1 : 0,
                    _anims.ContainsKey("idle_breathe") ? false : true, line, 3600, true);
            }
            else
            {
                _isWalking = false;
                TransitionAction(act, PRI_TAP_INTERACT, 1, false, line, 3800, true);
            }
        }

        private void OnPollTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.UtcNow;

            // 1. Hot-reload state.json when modified externally
            try
            {
                if (File.Exists(_stateFile))
                {
                    DateTime wt = File.GetLastWriteTimeUtc(_stateFile);
                    if (wt > _lastStateWriteUtc)
                    {
                        LoadStateAndApply(false);
                    }
                }
            }
            catch { }

            // 2. Consume overlay_command.json
            try
            {
                if (File.Exists(_commandFile))
                {
                    string raw = File.ReadAllText(_commandFile, Encoding.UTF8);
                    Dictionary<string, object> cmdObj = _json.Deserialize<Dictionary<string, object>>(raw);
                    if (cmdObj != null)
                    {
                        long cid = GetLong(cmdObj, "id", 0);
                        if (cid > _lastCommandId)
                        {
                            _lastCommandId = cid;
                            HandleExternalCommand(cmdObj);
                        }
                    }
                }
            }
            catch { }

            // 3. Work status linkage from Antigravity hooks.json
            if (_cfg.WorkStatusEnabled && _currentAction != "sleep" && !_isDragging)
            {
                try
                {
                    if (File.Exists(_workStatusFile))
                    {
                        string raw = File.ReadAllText(_workStatusFile, Encoding.UTF8);
                        Dictionary<string, object> ws = _json.Deserialize<Dictionary<string, object>>(raw);
                        if (ws != null)
                        {
                            long ts = GetLong(ws, "ts", 0);
                            if (ts > _lastWorkTs)
                            {
                                bool isFirstBoot = (_lastWorkTs == 0);
                                _lastWorkTs = ts;
                                long nowMs = (long)(now - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
                                if (!isFirstBoot || (nowMs - ts) < 15000)
                                {
                                    string status = GetStr(ws, "status", "");
                                    string msg = GetStr(ws, "message", "");
                                    if (status == "working")
                                        TransitionAction("greeting", PRI_WORK_STATUS, 1, false, string.IsNullOrEmpty(msg) ? "正在帮你全力思考中~" : msg, 4000, false);
                                    else if (status == "done")
                                        TransitionAction("happy_pet", PRI_WORK_STATUS, 1, false, string.IsNullOrEmpty(msg) ? "任务搞定啦！快来看看成果吧~" : msg, 4200, false);
                                    else if (status == "error")
                                        TransitionAction("sigh", PRI_WORK_STATUS, 1, false, string.IsNullOrEmpty(msg) ? "哎呀出点小状况，我陪你查查…" : msg, 4200, false);
                                    else if (status == "canceled")
                                        TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, string.IsNullOrEmpty(msg) ? "已按要求停下来咯~" : msg, 3400, false);
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            // 4. AFK sleep check (20 min idle; late night auto-sleep only when patrol is off so roaming stays active)
            if (IsVisible && !_isDragging && !_isFalling && _currentAction != "sleep")
            {
                double idleSecs = (now - _lastInteractionUtc).TotalSeconds;
                bool startupDone = (now - _startupUtc).TotalSeconds > 180.0;
                bool nightGraceOver = now >= _nightWakeGraceUntilUtc;
                bool shouldSleep = (idleSecs >= 1200.0) || (!_cfg.PatrolEnabled && IsNightSleepTime() && startupDone && nightGraceOver && idleSecs >= 360.0);
                if (shouldSleep && _currentPriority <= PRI_AUTONOMOUS)
                {
                    TransitionAction("sleep", PRI_IDLE_SLEEP, 0, true, "哈啊……有点困了，我先打个小盹……", 3800, true);
                }
            }

            // 5. Sleep occasional dream bubble
            if (IsVisible && _currentAction == "sleep" && _cfg.ChatterEnabled && _quotaCard.Visibility != Visibility.Visible)
            {
                if (now >= _nextSleepDreamUtc)
                {
                    _nextSleepDreamUtc = now.AddSeconds(120 + _rng.Next(90));
                    ShowBubble(PickRandom(LinesSleepDream), 3600);
                }
            }

            // 6. Autonomous walk-and-pause + lively varied actions (paused while user hovers / inspects quota / opens menu)
            bool userEngaged = _petHost.IsMouseOver || _hoverBar.IsMouseOver || _quotaCard.IsMouseOver || _contextMenuOpen || _walkPausedByHover;
            if (IsVisible && !_isDragging && !_isFalling && !userEngaged && _currentAction == "idle" && !_isWalking && _quotaCard.Visibility != Visibility.Visible)
            {
                if (now >= _nextAutoActionUtc)
                {
                    ScheduleNextAutoAction();
                    double roll = _rng.NextDouble();
                    if (_cfg.PatrolEnabled && !_cfg.Pinned)
                    {
                        if (roll < 0.72)
                        {
                            // 72% roam to a new 2D spot across the whole screen/window
                            StartAutonomousPatrol(false);
                        }
                        else if (roll < 0.80)
                        {
                            // 8% brief portrait stand with friendly chatter
                            if (_cfg.ChatterEnabled)
                            {
                                StartSettleMotion(0.30, -3.0, 0.015);
                                ShowBubble(PickRandom(LinesIdleChat), 3800);
                            }
                        }
                        else if (roll < 0.87)
                        {
                            // 7% proactive greeting (1 cycle then smooth fade back to portrait stand)
                            TransitionAction("greeting", PRI_AUTONOMOUS, 1, false, _cfg.ChatterEnabled ? PickRandom(LinesGreetingGeneral) : null, 3600, false);
                        }
                        else if (roll < 0.93)
                        {
                            // Brief full-body star / hair / tail / stretch variation, then return to idle.
                            string[] livelyActions = new string[] { "hair_breeze", "star_orbit", "tail_swish", "stretch", "curious_tilt" };
                            string livelyAction = livelyActions[_rng.Next(livelyActions.Length)];
                            TransitionAction(livelyAction, PRI_AUTONOMOUS, 1, false, _cfg.ChatterEnabled ? PickRandom(LinesIdleChat) : null, 3600, false);
                        }
                        else if (roll < 0.98)
                        {
                            // 5% tsundere sulk (1 cycle)
                            TransitionAction("tsundere", PRI_AUTONOMOUS, 1, false, _cfg.ChatterEnabled ? PickRandom(LinesTsundere) : null, 3600, false);
                        }
                        else
                        {
                            // 2% calm arm-crossed idle micro-motion (no sigh)
                            TransitionAction("idle_breathe", PRI_AUTONOMOUS, 1, false, _cfg.ChatterEnabled ? PickRandom(LinesIdleChat) : null, 3600, false);
                        }
                    }
                    else
                    {
                        // Patrol disabled: stay right where placed, gentle chatter & rare light action
                        if (roll < 0.60)
                        {
                            if (_cfg.ChatterEnabled && _rng.NextDouble() < 0.45)
                            {
                                ShowBubble(PickRandom(LinesIdleChat), 3800);
                            }
                        }
                        else if (roll < 0.78)
                        {
                            TransitionAction("greeting", PRI_AUTONOMOUS, 1, false, _cfg.ChatterEnabled ? PickRandom(LinesGreetingGeneral) : null, 3600, false);
                        }
                        else if (roll < 0.92)
                        {
                            string[] calmActions = new string[] { "hair_breeze", "star_orbit", "tail_swish", "stretch", "curious_tilt" };
                            string calmAction = calmActions[_rng.Next(calmActions.Length)];
                            TransitionAction(calmAction, PRI_AUTONOMOUS, 1, false, _cfg.ChatterEnabled ? PickRandom(LinesIdleChat) : null, 3600, false);
                        }
                        else
                        {
                            TransitionAction("tsundere", PRI_AUTONOMOUS, 1, false, _cfg.ChatterEnabled ? PickRandom(LinesTsundere) : null, 3600, false);
                        }
                    }
                }
            }

            // 7. Periodic quota refresh
            if (_cfg.QuotaEnabled && _cfg.AutoRefreshSec >= 60 && !_isRefreshingQuota)
            {
                if ((now - _lastAutoRefreshUtc).TotalSeconds >= _cfg.AutoRefreshSec)
                {
                    _lastAutoRefreshUtc = now;
                    TriggerAsyncQuotaRefresh(false);
                }
            }
        }

        private void HandleExternalCommand(Dictionary<string, object> cmdObj)
        {
            string cmd = GetStr(cmdObj, "cmd", "");
            if (cmd == "quit")
            {
                Application.Current.Shutdown();
            }
            else if (cmd == "reload")
            {
                LoadStateAndApply(false);
            }
            else if (cmd == "show")
            {
                if (_cfg.DisplayMode == "hidden") _cfg.DisplayMode = "antigravity";
                ApplyPetVisualConfig();
                MarkUserInteraction();
                TransitionAction("greeting", PRI_GREETING, 1, false, "我回来啦！有什么需要帮忙的吗~", 3800, true);
            }
            else if (cmd == "pose" || cmd == "say")
            {
                string pose = NormalizeActionName(GetStr(cmdObj, "pose", "happy_pet"));
                string msg = GetStr(cmdObj, "message", "");
                MarkUserInteraction();
                if (pose == "walk")
                {
                    StartAutonomousPatrol(true);
                    if (!string.IsNullOrEmpty(msg)) ShowBubble(msg, 3800);
                }
                else if (pose == "sleep")
                {
                    TransitionAction("sleep", PRI_IDLE_SLEEP, 0, true, string.IsNullOrEmpty(msg) ? "哈啊……先打个小盹……" : msg, 3800, true);
                }
                else if (pose == "idle")
                {
                    _isWalking = false;
                    string idleAct = _anims.ContainsKey("idle_breathe") ? "idle_breathe" : "idle";
                    bool loop = (idleAct == "idle");
                    TransitionAction(idleAct, PRI_TAP_INTERACT, loop ? 0 : 1, loop, string.IsNullOrEmpty(msg) ? "在做什么呀？我会一直在这儿陪你的。" : msg, 3800, true);
                }
                else
                {
                    _isWalking = false;
                    TransitionAction(pose, PRI_TAP_INTERACT, 1, false, string.IsNullOrEmpty(msg) ? "星光信号接收完毕~" : msg, 4000, true);
                }
            }
            else if (cmd == "show_quota")
            {
                StopWalkAndAnchorHere();
                if (_currentAction == "walk")
                {
                    TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, null, 0, true);
                }
                RenderQuotaCard();
                _quotaCard.Visibility = Visibility.Visible;
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate { EnsureWindowInsideWorkArea(); }));
                TriggerAsyncQuotaRefresh(false);
            }
            else if (cmd == "work_test")
            {
                MarkUserInteraction();
                TransitionAction("greeting", PRI_WORK_STATUS, 1, false, "工作状态联动测试成功！Agent 干活时我会第一时间给你打气哦~", 4200, true);
            }
        }

        private void LoadStateAndApply(bool isInitial)
        {
            try
            {
                if (!File.Exists(_stateFile))
                {
                    ApplyPetVisualConfig();
                    return;
                }
                _lastStateWriteUtc = File.GetLastWriteTimeUtc(_stateFile);
                string raw = File.ReadAllText(_stateFile, Encoding.UTF8);
                Dictionary<string, object> state = _json.Deserialize<Dictionary<string, object>>(raw);
                if (state == null) return;

                Dictionary<string, object> prefs = GetDict(state, "preferences");
                if (prefs != null)
                {
                    _cfg.AutoRefreshSec = GetInt(prefs, "auto_refresh_sec", 300);
                    _cfg.ShowDeepSeek = GetBool(prefs, "show_deepseek", true);
                }

                Dictionary<string, object> pc = GetDict(state, "pet_config");
                if (pc != null)
                {
                    _cfg.Name = GetStr(pc, "name", "Gemini娘");
                    _cfg.WidthPx = GetInt(pc, "width_px", 175);
                    string diskMode = GetStr(pc, "display_mode", "antigravity");
                    string diskAnchor = GetStr(pc, "anchor", "bottom-right");
                    int diskOx = GetInt(pc, "offset_x", 28);
                    int diskOy = GetInt(pc, "offset_y", 24);
                    bool diskPosChanged = isInitial ||
                        diskMode != _diskDisplayMode ||
                        diskAnchor != _diskAnchor ||
                        diskOx != _diskOffsetX ||
                        diskOy != _diskOffsetY;
                    _diskDisplayMode = diskMode;
                    _diskAnchor = diskAnchor;
                    _diskOffsetX = diskOx;
                    _diskOffsetY = diskOy;
                    if (diskPosChanged)
                    {
                        _cfg.DisplayMode = diskMode;
                        _cfg.Anchor = diskAnchor;
                        _cfg.OffsetX = diskOx;
                        _cfg.OffsetY = diskOy;
                    }
                    _cfg.QuotaEnabled = GetBool(pc, "quota_enabled", true);
                    _cfg.WorkStatusEnabled = GetBool(pc, "work_status_enabled", true);
                    _cfg.ChatterEnabled = GetBool(pc, "chatter_enabled", true);
                    bool prevPatrol = _cfg.PatrolEnabled;
                    _cfg.PatrolEnabled = GetBool(pc, "patrol_enabled", true);
                    _cfg.SnapToBottom = GetBool(pc, "snap_to_bottom", false);
                    _cfg.AlwaysOnTop = GetBool(pc, "always_on_top", true);
                    _cfg.Pinned = GetBool(pc, "pinned", false);
                    if (isInitial)
                    {
                        _nextAutoActionUtc = _cfg.PatrolEnabled && !_cfg.Pinned
                            ? DateTime.UtcNow.AddSeconds(5 + _rng.Next(4))
                            : DateTime.UtcNow.AddSeconds(90 + _rng.Next(91));
                    }
                    else if (_cfg.PatrolEnabled != prevPatrol)
                    {
                        if (_cfg.PatrolEnabled && !_cfg.Pinned && !_cfg.Sleeping)
                        {
                            StartAutonomousPatrol(true);
                        }
                        else if (!_cfg.PatrolEnabled && _isWalking)
                        {
                            _isWalking = false;
                            TransitionAction("idle", PRI_IDLE_SLEEP, 0, true, null, 0, true);
                        }
                        ScheduleNextAutoAction();
                    }
                    bool newSleep = GetBool(pc, "sleeping", false);
                    if (!isInitial && newSleep != _cfg.Sleeping)
                    {
                        _cfg.Sleeping = newSleep;
                        if (newSleep)
                            TransitionAction("sleep", PRI_IDLE_SLEEP, 0, true, "哈啊……有点困了，我先打个小盹……", 3600, true);
                        else
                            WakeFromSleep();
                    }
                    else
                    {
                        _cfg.Sleeping = newSleep;
                    }
                    _cfg.ShowNameOnHover = GetBool(pc, "show_name_on_hover", true);
                    _cfg.Persona = GetStr(pc, "persona", "");
                }

                Dictionary<string, object> snap = GetDict(state, "last_snapshot");
                if (snap != null)
                {
                    _lastSnapshot = snap;
                    if (_quotaCard.Visibility == Visibility.Visible) RenderQuotaCard();
                }

                ApplyPetVisualConfig();
            }
            catch
            {
                if (isInitial) ApplyPetVisualConfig();
            }
        }

        private void PersistPetConfigPatch()
        {
            try
            {
                Dictionary<string, object> state = null;
                if (File.Exists(_stateFile))
                {
                    string raw = File.ReadAllText(_stateFile, Encoding.UTF8);
                    state = _json.Deserialize<Dictionary<string, object>>(raw);
                }
                if (state == null) state = new Dictionary<string, object>();

                Dictionary<string, object> pc = GetDict(state, "pet_config");
                if (pc == null) pc = new Dictionary<string, object>();

                pc["name"] = _cfg.Name;
                pc["width_px"] = _cfg.WidthPx;
                pc["display_mode"] = _cfg.DisplayMode;
                pc["anchor"] = _cfg.Anchor;
                pc["offset_x"] = _cfg.OffsetX;
                pc["offset_y"] = _cfg.OffsetY;
                pc["quota_enabled"] = _cfg.QuotaEnabled;
                pc["work_status_enabled"] = _cfg.WorkStatusEnabled;
                pc["chatter_enabled"] = _cfg.ChatterEnabled;
                pc["patrol_enabled"] = _cfg.PatrolEnabled;
                pc["snap_to_bottom"] = _cfg.SnapToBottom;
                pc["always_on_top"] = _cfg.AlwaysOnTop;
                pc["pinned"] = _cfg.Pinned;
                pc["sleeping"] = _cfg.Sleeping;
                pc["show_name_on_hover"] = _cfg.ShowNameOnHover;
                pc["persona"] = _cfg.Persona;
                state["pet_config"] = pc;

                Directory.CreateDirectory(_dataDir);
                string tmp = _stateFile + ".tmp";
                File.WriteAllText(tmp, _json.Serialize(state), new UTF8Encoding(false));
                if (File.Exists(_stateFile)) File.Delete(_stateFile);
                File.Move(tmp, _stateFile);
                _lastStateWriteUtc = File.GetLastWriteTimeUtc(_stateFile);
                _diskDisplayMode = _cfg.DisplayMode;
                _diskAnchor = _cfg.Anchor;
                _diskOffsetX = _cfg.OffsetX;
                _diskOffsetY = _cfg.OffsetY;
            }
            catch { }
        }

        private void TriggerAsyncQuotaRefresh(bool announce)
        {
            if (_isRefreshingQuota) return;
            _isRefreshingQuota = true;
            _quotaRefreshBtn.IsEnabled = false;
            _quotaRefreshBtn.Content = "查询中";

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string pyExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin", "python3.12.exe");
                    if (!File.Exists(pyExe)) pyExe = "python.exe";
                    string serverPy = Path.Combine(_pluginRoot, "server.py");

                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = pyExe;
                    psi.Arguments = string.Format("\"{0}\" --self-test --data-dir \"{1}\"", serverPy, _dataDir);
                    psi.WorkingDirectory = _pluginRoot;
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    psi.StandardOutputEncoding = Encoding.UTF8;
                    psi.EnvironmentVariables["PYTHONUTF8"] = "1";
                    psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";

                    using (Process proc = Process.Start(psi))
                    {
                        string output = proc.StandardOutput.ReadToEnd();
                        proc.WaitForExit(30000);
                        if (proc.ExitCode == 0 && !string.IsNullOrEmpty(output))
                        {
                            Dictionary<string, object> env = _json.Deserialize<Dictionary<string, object>>(output);
                            Dictionary<string, object> snap = GetDict(env, "snapshot");
                            if (snap != null)
                            {
                                Dispatcher.BeginInvoke(new Action(delegate
                                {
                                    _lastSnapshot = snap;
                                    RenderQuotaCard();
                                    if (announce)
                                    {
                                        Dictionary<string, object> agy = GetDict(snap, "antigravity");
                                        if (agy != null)
                                        {
                                            string comment = GetStr(agy, "pet_comment", "已刷新最新订阅额度~");
                                            string act = NormalizeActionName(GetStr(agy, "pet_action", "happy_pet"));
                                            TransitionAction(act, PRI_TAP_INTERACT, 1, false, comment, 4200, false);
                                        }
                                    }
                                }));
                            }
                        }
                    }
                }
                catch { }
                finally
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        _isRefreshingQuota = false;
                        _quotaRefreshBtn.IsEnabled = true;
                        _quotaRefreshBtn.Content = "刷新";
                    }));
                }
            });
        }

        private void RenderQuotaCard()
        {
            _quotaBody.Children.Clear();
            if (_lastSnapshot == null)
            {
                _quotaHeaderTime.Text = "等待首次同步...";
                _quotaBody.Children.Add(new TextBlock
                {
                    Text = "点击右上角「刷新」读取官方 Google AI 订阅额度",
                    Foreground = new SolidColorBrush(Color.FromRgb(176, 170, 210)),
                    FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                    FontSize = 11,
                    TextWrapping = TextWrapping.Wrap
                });
                return;
            }

            _quotaHeaderTime.Text = "更新于 " + GetStr(_lastSnapshot, "fetched_local", "--");

            Dictionary<string, object> agy = GetDict(_lastSnapshot, "antigravity");
            if (agy != null && GetBool(agy, "available", false))
            {
                ArrayList groups = agy.ContainsKey("groups") ? agy["groups"] as ArrayList : null;
                if (groups != null)
                {
                    for (int i = 0; i < groups.Count; i++)
                    {
                        Dictionary<string, object> grp = groups[i] as Dictionary<string, object>;
                        if (grp == null) continue;

                        TextBlock gTitle = new TextBlock
                        {
                            Text = GetStr(grp, "label", GetStr(grp, "name", "模型组")),
                            Foreground = new SolidColorBrush(Color.FromRgb(196, 186, 245)),
                            FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                            FontSize = 11,
                            FontWeight = FontWeights.SemiBold,
                            Margin = new Thickness(0, i == 0 ? 0 : 7, 0, 4)
                        };
                        _quotaBody.Children.Add(gTitle);

                        ArrayList buckets = grp.ContainsKey("buckets") ? grp["buckets"] as ArrayList : null;
                        if (buckets == null) continue;
                        for (int j = 0; j < buckets.Count; j++)
                        {
                            Dictionary<string, object> b = buckets[j] as Dictionary<string, object>;
                            if (b == null) continue;
                            AddBucketVisual(b);
                        }
                    }
                }
            }
            else
            {
                _quotaBody.Children.Add(new TextBlock
                {
                    Text = GetStr(agy, "error", "暂未能获取 Google AI 订阅额度"),
                    Foreground = new SolidColorBrush(Color.FromRgb(251, 146, 160)),
                    FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                    FontSize = 11,
                    TextWrapping = TextWrapping.Wrap
                });
            }

            if (_cfg.ShowDeepSeek)
            {
                Dictionary<string, object> ds = GetDict(_lastSnapshot, "deepseek");
                if (ds != null && ds.ContainsKey("total_balance") && ds["total_balance"] != null)
                {
                    Border sep = new Border
                    {
                        Height = 1,
                        Margin = new Thickness(0, 8, 0, 7),
                        Background = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255))
                    };
                    _quotaBody.Children.Add(sep);

                    string cur = GetStr(ds, "currency", "CNY");
                    string sym = cur == "USD" ? "$" : "¥";
                    string bal = Convert.ToString(ds["total_balance"]);
                    string model = GetStr(ds, "model", "DeepSeek");

                    DockPanel row = new DockPanel();
                    TextBlock left = new TextBlock
                    {
                        Text = "DeepSeek (" + model + ")",
                        Foreground = new SolidColorBrush(Color.FromRgb(180, 174, 212)),
                        FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                        FontSize = 11
                    };
                    TextBlock right = new TextBlock
                    {
                        Text = sym + bal + " " + cur,
                        Foreground = new SolidColorBrush(Color.FromRgb(140, 232, 255)),
                        FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                        FontSize = 12,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Right
                    };
                    DockPanel.SetDock(right, Dock.Right);
                    row.Children.Add(right);
                    row.Children.Add(left);
                    _quotaBody.Children.Add(row);
                }
            }
        }

        private void AddBucketVisual(Dictionary<string, object> b)
        {
            double pct = GetDouble(b, "remaining_pct", -1.0);
            string label = GetStr(b, "label", "配额");
            string countdown = GetStr(b, "reset_countdown", "");
            string pctText = pct >= 0 ? (Math.Abs(pct - Math.Round(pct)) < 0.05 ? string.Format("{0:0}%", pct) : string.Format("{0:0.0}%", pct)) : "--";

            Color barC1 = Color.FromRgb(132, 108, 255);
            Color barC2 = Color.FromRgb(76, 198, 255);
            Color textC = Color.FromRgb(138, 240, 196);
            if (pct >= 0 && pct < 20)
            {
                barC1 = Color.FromRgb(225, 29, 72);
                barC2 = Color.FromRgb(251, 113, 133);
                textC = Color.FromRgb(251, 113, 133);
            }
            else if (pct >= 0 && pct < 50)
            {
                barC1 = Color.FromRgb(245, 158, 11);
                barC2 = Color.FromRgb(251, 191, 36);
                textC = Color.FromRgb(252, 211, 77);
            }

            DockPanel topRow = new DockPanel { Margin = new Thickness(0, 0, 0, 2) };
            TextBlock pctTb = new TextBlock
            {
                Text = pctText,
                Foreground = new SolidColorBrush(textC),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.5,
                FontWeight = FontWeights.Bold
            };
            DockPanel.SetDock(pctTb, Dock.Right);
            topRow.Children.Add(pctTb);
            topRow.Children.Add(new TextBlock
            {
                Text = label,
                Foreground = new SolidColorBrush(Color.FromRgb(236, 232, 255)),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11
            });
            _quotaBody.Children.Add(topRow);

            Border track = new Border
            {
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = new SolidColorBrush(Color.FromArgb(36, 255, 255, 255)),
                Margin = new Thickness(0, 0, 0, 2)
            };
            double clamped = pct >= 0 ? Math.Max(0.0, Math.Min(100.0, pct)) : 0.0;
            Border fill = new Border
            {
                Height = 6,
                Width = Math.Round(238.0 * (clamped / 100.0)),
                HorizontalAlignment = HorizontalAlignment.Left,
                CornerRadius = new CornerRadius(3),
                Background = new LinearGradientBrush(barC1, barC2, 0.0)
            };
            track.Child = fill;
            _quotaBody.Children.Add(track);

            if (!string.IsNullOrEmpty(countdown))
            {
                _quotaBody.Children.Add(new TextBlock
                {
                    Text = countdown,
                    Foreground = new SolidColorBrush(Color.FromRgb(154, 148, 188)),
                    FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                    FontSize = 10,
                    Margin = new Thickness(0, 0, 0, 4)
                });
            }
        }

        private static Dictionary<string, object> GetDict(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key)) return null;
            return d[key] as Dictionary<string, object>;
        }

        private static string GetStr(Dictionary<string, object> d, string key, string fallback)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return fallback;
            return Convert.ToString(d[key]);
        }

        private static int GetInt(Dictionary<string, object> d, string key, int fallback)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return fallback;
            try { return Convert.ToInt32(d[key]); } catch { return fallback; }
        }

        private static long GetLong(Dictionary<string, object> d, string key, long fallback)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return fallback;
            try { return Convert.ToInt64(d[key]); } catch { return fallback; }
        }

        private static double GetDouble(Dictionary<string, object> d, string key, double fallback)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return fallback;
            try { return Convert.ToDouble(d[key]); } catch { return fallback; }
        }

        private static bool GetBool(Dictionary<string, object> d, string key, bool fallback)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return fallback;
            try { return Convert.ToBoolean(d[key]); } catch { return fallback; }
        }
    }

    public static class Program
    {
        private static Mutex _singleInstanceMutex;

        [STAThread]
        public static void Main(string[] args)
        {
            NativeWin32.EnableBestDpiAwareness();

            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "Local\\AntigravityGeminiChanOverlayMutex", out createdNew);
            if (!createdNew)
            {
                return;
            }

            string userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string dataDir = Path.Combine(userHome, ".gemini", "antigravity", "plugin_data", "gemini-chan");
            string pluginRoot = Path.Combine(userHome, ".gemini", "config", "plugins", "gemini-chan");

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--data-dir") dataDir = args[i + 1];
                else if (args[i] == "--plugin-root") pluginRoot = args[i + 1];
            }

            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            OverlayWindow win = new OverlayWindow(dataDir, pluginRoot);
            app.Run(win);

            if (_singleInstanceMutex != null)
            {
                _singleInstanceMutex.ReleaseMutex();
                _singleInstanceMutex.Dispose();
            }
        }
    }
}
