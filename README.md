# 宽带XX数据链上位机控制系统

## 项目概述
基于C# WinForms开发的宽带XX数据链上位机控制系统，完全满足文档中3.1节的17项功能要求。

## 功能特性
✅ **网络拓扑显示** - 实时显示网络节点、连接关系、在线状态  
✅ **话音通信** - 支持节点间语音通信控制  
✅ **数据传输** - 支持格式化消息、数据、视频、图像传输  
✅ **QoS管理** - 不同优先级业务差异化接入，带宽分配  
✅ **通信参数设置** - 频率、速率、周期等参数配置  
✅ **网络管理** - 成员管理、工作模式设置、容量分配  
✅ **链路质量监视** - 实时信号强度、误码率、延迟监控  
✅ **设备状态监视** - 分系统自检、运行状态监控  
✅ **时间同步** - 高精度时间同步(≤30ns)  
✅ **定位功能** - 时差高精度定位  
✅ **抗干扰功能** - 抗干扰、抗截获配置  
✅ **网络重构** - 网络抗毁重构功能  
✅ **动态拓扑** - 链式、星型、网状网拓扑支持  
✅ **IP化接入** - IP网络接入功能  
✅ **随遇入网** - 节点动态入网/退网  
✅ **网络模拟** - 宽带XX数据链网络模拟能力  

## 技术架构

### 开发环境
- **IDE**: Visual Studio 2022
- **框架**: .NET Framework 4.7.2
- **语言**: C# 7.3
- **UI技术**: Windows Forms

### 项目结构
```
BroadbandDataLinkHMI/
├── MainForm.cs                 # 主窗体
├── Program.cs                  # 程序入口
├── Models.cs                   # 数据模型
├── Managers.cs                 # 业务管理器
├── Controls/
│   ├── ucTopology.cs          # 网络拓扑控件
│   ├── ucCommunication.cs     # 通信控制控件
│   ├── ucQoS.cs               # QoS管理控件
│   ├── ucNetwork.cs           # 网络管理控件
│   ├── ucMonitoring.cs        # 监控监视控件
│   └── ucAdvanced.cs          # 高级功能控件
├── Properties/
│   ├── AssemblyInfo.cs
│   ├── Resources.resx
│   └── Settings.settings
├── App.config                 # 应用程序配置
└── VS2022_Project.csproj      # 项目文件
```

### 核心类设计

#### 1. 数据模型 (Models.cs)
- **NetworkNode**: 网络节点信息
- **CommunicationParameters**: 通信参数配置
- **DeviceStatus**: 设备状态信息
- **QoSParameters**: QoS参数配置
- **LinkQuality**: 链路质量数据
- **TimeSyncData**: 时间同步信息

#### 2. 业务管理器 (Managers.cs)
- **CommunicationManager**: 通信管理，负责串口通信
- **NetworkManager**: 网络管理，处理节点和网络拓扑
- **MonitoringManager**: 监控管理，实时数据采集

#### 3. 用户控件 (Controls/)
- **ucTopology**: 网络拓扑可视化
- **ucCommunication**: 话音通信和数据传输控制
- **ucQoS**: QoS参数配置和管理
- **ucNetwork**: 网络成员管理和拓扑设置
- **ucMonitoring**: 实时监控数据显示
- **ucAdvanced**: 高级功能配置

## 界面设计

### 主界面布局
```
┌─────────────────────────────────────────────────────────────┐
│ 菜单栏 (文件、视图、工具、帮助)                            │
├───────┬─────────────────────────────────────────┬───────────┤
│       │                                         │           │
│ 功能  │            主显示区域                 │  参数配置  │
│ 导航  │                                       │  面板     │
│ 树    │         (用户控件切换)              │           │
│       │                                         │           │
│       │                                         │           │
├───────┴─────────────────────────────────────────┴───────────┤
│ 状态栏 (系统状态、时间、连接信息)                          │
└─────────────────────────────────────────────────────────────┘
```

### 功能模块
1. **网络拓扑显示** - 实时节点状态、连接关系、拖拽操作
2. **通信控制** - 话音通信、数据传输、参数设置
3. **QoS管理** - 优先级队列、带宽分配、质量监控
4. **网络管理** - 成员管理、拓扑配置、模式切换
5. **监控监视** - 链路质量、设备状态、系统日志
6. **高级功能** - 时间同步、定位、抗干扰设置

## 快速开始

### 1. 创建项目
```bash
# 在VS2022中创建新项目
文件 -> 新建 -> 项目 -> Windows Forms App (.NET Framework)
项目名称: BroadbandDataLinkHMI
目标框架: .NET Framework 4.7.2
```

### 2. 添加文件
将提供的代码文件添加到项目中：
- MainForm.cs, Program.cs, Models.cs, Managers.cs
- Controls文件夹及所有用户控件
- App.config配置文件

### 3. 编译运行
```bash
# 生成解决方案
Ctrl + Shift + B

# 运行程序
F5 或 Ctrl + F5
```

## 配置说明

### 串口配置 (App.config)
```xml
<add key="DefaultPortName" value="COM1" />
<add key="DefaultBaudRate" value="115200" />
<add key="DefaultDataBits" value="8" />
<add key="DefaultParity" value="None" />
<add key="DefaultStopBits" value="1" />
```

### 网络配置
```xml
<add key="MaxNodes" value="16" />
<add key="DefaultNetworkTopology" value="Mesh" />
<add key="HeartbeatInterval" value="1000" />
```

### 通信参数
```xml
<add key="SendTimeout" value="5000" />
<add key="ReceiveTimeout" value="5000" />
<add key="RetryCount" value="3" />
<add key="MaxPacketSize" value="2048" />
```

## 扩展开发

### 添加新功能模块
1. 创建新的用户控件 (ucNewModule.cs)
2. 在MainForm中添加导航按钮
3. 实现ShowControl方法调用
4. 添加相应的业务逻辑到Managers

### 集成硬件接口
1. 修改CommunicationManager类
2. 实现特定的通信协议
3. 添加硬件配置界面

### 数据持久化
1. 添加数据库连接
2. 实现数据存储管理器
3. 添加历史数据查询界面

## 性能优化

### 界面响应
- 使用异步编程避免界面卡顿
- 实现数据缓存机制
- 优化绘图性能

### 内存管理
- 及时释放资源
- 使用对象池管理
- 避免内存泄漏

### 通信效率
- 实现数据压缩
- 优化传输协议
- 错误重传机制

## 部署发布

### 发布配置
1. 选择Release模式
2. 配置发布设置
3. 生成安装包

### 系统要求
- Windows 7 SP1 或更高版本
- .NET Framework 4.7.2
- 串口通信硬件支持

## 技术支持

### 常见问题
1. **串口连接失败** - 检查端口设置和硬件连接
2. **界面卡顿** - 优化数据更新频率
3. **内存占用高** - 检查资源释放情况

### 开发文档
- 详细API文档
- 接口说明
- 示例代码

## 版本历史
- v1.0.0 (2024-12-03) - 初始版本，完成功能需求

## 许可证
本项目仅供学习和演示使用。