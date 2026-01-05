using System;
using System.Collections.Generic;
using System.Drawing;

namespace BroadbandDataLinkHMI.Models
{
    // 网络节点类
    public class NetworkNode
    {
        public string NodeId { get; set; }
        public string NodeName { get; set; }
        public NodeType Type { get; set; }
        public NodeStatus Status { get; set; }
        public Point Position { get; set; }
        public Dictionary<string, object> Properties { get; set; }
        
        // 节点性能参数
        public double SignalStrength { get; set; }
        public double TransmissionRate { get; set; }
        public double PacketLossRate { get; set; }
        public DateTime LastUpdateTime { get; set; }
        
        public NetworkNode()
        {
            Properties = new Dictionary<string, object>();
            LastUpdateTime = DateTime.Now;
        }
    }

    // 节点类型枚举
    public enum NodeType
    {
        Master,     // 主节点
        Slave,      // 从节点
        Relay,      // 中继节点
        Gateway     // 网关节点
    }

    // 节点状态枚举
    public enum NodeStatus
    {
        Online,     // 在线
        Offline,    // 离线
        Error,      // 错误
        Maintenance // 维护中
    }

    // 通信参数类
    public class CommunicationParameters
    {
        public string Frequency { get; set; }           // 通信频率
        public int BaudRate { get; set; }               // 波特率
        public int DataBits { get; set; }               // 数据位
        public int StopBits { get; set; }               // 停止位
        public string Parity { get; set; }              // 校验位
        public int SendInterval { get; set; }           // 发送间隔
        public int PacketSize { get; set; }             // 数据包大小
        public int RetryCount { get; set; }             // 重试次数
        public int Timeout { get; set; }                // 超时时间
        
        public CommunicationParameters()
        {
            Frequency = "2400MHz";
            BaudRate = 115200;
            DataBits = 8;
            StopBits = 1;
            Parity = "None";
            SendInterval = 100;
            PacketSize = 1024;
            RetryCount = 3;
            Timeout = 5000;
        }
    }

    // 设备状态类
    public class DeviceStatus
    {
        public bool IsConnected { get; set; }
        public string DeviceType { get; set; }
        public string FirmwareVersion { get; set; }
        public DateTime LastHeartbeat { get; set; }
        public Dictionary<string, bool> SubsystemStatus { get; set; }
        public List<string> ErrorMessages { get; set; }
        
        public DeviceStatus()
        {
            SubsystemStatus = new Dictionary<string, bool>();
            ErrorMessages = new List<string>();
            LastHeartbeat = DateTime.Now;
        }
    }

    // QoS参数类
    public class QoSParameters
    {
        public bool QoSEnabled { get; set; }
        public int HighPriorityBandwidth { get; set; }      // 高优先级带宽(%)
        public int MediumPriorityBandwidth { get; set; }    // 中优先级带宽(%)
        public int LowPriorityBandwidth { get; set; }       // 低优先级带宽(%)
        public int MaxLatency { get; set; }                // 最大延迟(ms)
        public int MaxJitter { get; set; }                 // 最大抖动(ms)
        public Dictionary<string, int> MessagePriorities { get; set; }
        
        public QoSParameters()
        {
            QoSEnabled = true;
            HighPriorityBandwidth = 50;
            MediumPriorityBandwidth = 30;
            LowPriorityBandwidth = 20;
            MaxLatency = 100;
            MaxJitter = 10;
            MessagePriorities = new Dictionary<string, int>();
        }
    }

    // 消息类
    public class NetworkMessage
    {
        public string MessageId { get; set; }
        public string SourceNodeId { get; set; }
        public string TargetNodeId { get; set; }
        public MessageType Type { get; set; }
        public int Priority { get; set; }
        public byte[] Data { get; set; }
        public DateTime Timestamp { get; set; }
        public MessageStatus Status { get; set; }
        
        public NetworkMessage()
        {
            MessageId = Guid.NewGuid().ToString();
            Timestamp = DateTime.Now;
            Status = MessageStatus.Pending;
        }
    }

    // 消息类型枚举
    public enum MessageType
    {
        Voice,          // 语音
        Data,           // 数据
        Video,          // 视频
        Image,          // 图像
        Control,        // 控制
        Status,         // 状态
        Emergency       // 紧急
    }

    // 消息状态枚举
    public enum MessageStatus
    {
        Pending,        // 待发送
        Sending,        // 发送中
        Sent,           // 已发送
        Received,       // 已接收
        Failed,         // 发送失败
        Timeout         // 超时
    }

    // 链路质量类
    public class LinkQuality
    {
        public string NodeId { get; set; }
        public double SignalStrength { get; set; }          // 信号强度(dBm)
        public double SignalToNoiseRatio { get; set; }      // 信噪比(dB)
        public double BitErrorRate { get; set; }            // 误码率
        public double PacketLossRate { get; set; }          // 丢包率
        public double Latency { get; set; }                 // 延迟(ms)
        public double Throughput { get; set; }              // 吞吐量(Mbps)
        public LinkQualityLevel QualityLevel { get; set; }  // 质量等级
        public DateTime LastUpdateTime { get; set; }
        
        public LinkQuality()
        {
            LastUpdateTime = DateTime.Now;
        }
    }

    // 链路质量等级枚举
    public enum LinkQualityLevel
    {
        Excellent,  // 优秀
        Good,       // 良好
        Fair,       // 一般
        Poor,       // 较差
        Bad         // 很差
    }

    // 网络配置类
    public class NetworkConfiguration
    {
        public string NetworkId { get; set; }
        public string NetworkName { get; set; }
        public NetworkTopology Topology { get; set; }
        public int MaxNodes { get; set; }
        public List<string> AllowedNodes { get; set; }
        public Dictionary<string, object> ExtendedProperties { get; set; }
        
        public NetworkConfiguration()
        {
            AllowedNodes = new List<string>();
            ExtendedProperties = new Dictionary<string, object>();
            MaxNodes = 16;
        }
    }

    // 网络拓扑枚举
    public enum NetworkTopology
    {
        Star,       // 星型
        Mesh,       // 网状
        Tree,       // 树型
        Chain,      // 链式
        Hybrid      // 混合
    }

    // 时间同步类
    public class TimeSyncData
    {
        public string MasterNodeId { get; set; }
        public DateTime MasterTime { get; set; }
        public DateTime LocalTime { get; set; }
        public double TimeOffset { get; set; }
        public double SyncAccuracy { get; set; }
        public TimeSyncStatus Status { get; set; }
        
        public TimeSyncData()
        {
            SyncAccuracy = 30; // 默认30ns精度
            Status = TimeSyncStatus.Synced;
        }
    }

    // 时间同步状态枚举
    public enum TimeSyncStatus
    {
        Synced,         // 已同步
        Syncing,        // 同步中
        NotSynced,      // 未同步
        Error           // 同步错误
    }

    // 定位信息类
    public class PositioningData
    {
        public string NodeId { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double Altitude { get; set; }
        public double Speed { get; set; }
        public double Direction { get; set; }
        public double PositionAccuracy { get; set; }
        public DateTime LastUpdateTime { get; set; }
        
        public PositioningData()
        {
            PositionAccuracy = 10; // 默认10米精度
            LastUpdateTime = DateTime.Now;
        }
    }
}