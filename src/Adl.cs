// AMD 显卡传感器（ADL2 PMLog）：功耗 / 占用率 / 温度
using System;
using System.Runtime.InteropServices;

namespace WinTool
{
    internal static class Adl
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr MallocCb(int size);

        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Main_Control_Create(MallocCb callback, int enumConnectedAdapters, out IntPtr context);

        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_New_QueryPMLogData_Get(IntPtr context, int adapterIndex, IntPtr data);

        private static readonly MallocCb _malloc = new MallocCb(Malloc);
        private static IntPtr _ctx = IntPtr.Zero;
        private static IntPtr _buf = IntPtr.Zero;
        private static bool _tried;
        private static bool _ok;
        public static string LastRaw = "";
        private const int StructSize = 4 + 256 * 8;

        // 实测传感器编号（RX 5700 / Adrenalin 25.x）：
        //   23 = 显卡功耗(W)，19 = 占用率(%)，8 = 温度(°C)
        private const int IdxPower = 23;
        private const int IdxUsage = 19;
        private const int IdxTemp = 8;

        private static IntPtr Malloc(int size) { return Marshal.AllocHGlobal(size); }

        private static void Init()
        {
            if (_tried) return;
            _tried = true;
            try
            {
                int rc = ADL2_Main_Control_Create(_malloc, 1, out _ctx);
                if (rc != 0 || _ctx == IntPtr.Zero) { _ok = false; return; }
                _buf = Marshal.AllocHGlobal(StructSize + 64);
                _ok = true;
            }
            catch
            {
                _ok = false;
            }
        }

        /// <summary>读取显卡传感器；任一项读不到返回 -1。</summary>
        public static void Read(out int powerW, out int usagePct, out int tempC)
        {
            powerW = -1;
            usagePct = -1;
            tempC = -1;
            Init();
            if (!_ok) return;
            try
            {
                for (int i = 0; i < StructSize + 64; i++) Marshal.WriteByte(_buf, i, 0);
                Marshal.WriteInt32(_buf, 0, StructSize);
                int rc = ADL2_New_QueryPMLogData_Get(_ctx, 0, _buf);
                if (rc != 0) return;

                int sup, val;
                sup = Marshal.ReadInt32(_buf, 4 + IdxPower * 8);
                val = Marshal.ReadInt32(_buf, 4 + IdxPower * 8 + 4);
                // 功耗：0~600 W 才认；有功耗必须有温度，空闲不该超过 250 W
                if (sup != 0 && val >= 0 && val <= 600) powerW = val;

                sup = Marshal.ReadInt32(_buf, 4 + IdxUsage * 8);
                val = Marshal.ReadInt32(_buf, 4 + IdxUsage * 8 + 4);
                if (sup != 0 && val >= 0 && val <= 100) usagePct = val;

                sup = Marshal.ReadInt32(_buf, 4 + IdxTemp * 8);
                val = Marshal.ReadInt32(_buf, 4 + IdxTemp * 8 + 4);
                if (sup != 0 && val >= 10 && val <= 110) tempC = val;

                // 交叉校验：驱动换了 / 传感器编号变了就丢弃，宁可显示 —
                if (powerW > 0 && tempC < 0) powerW = -1;
                if (powerW > 250 && usagePct >= 0 && usagePct < 5) powerW = -1;
                if (powerW > 0 && usagePct >= 0 && powerW < 3 && usagePct > 90) powerW = -1;
                LastRaw = "p=" + powerW + " u=" + usagePct + " t=" + tempC;
            }
            catch
            {
                _ok = false;
            }
        }
    }
}
