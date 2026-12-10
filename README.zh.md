# dotnetframe 

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)
![Platform](https://img.shields.io/badge/Platform-AnyCPU%20%7C%20x64-lightgrey)
![Language](https://img.shields.io/badge/C%23-99.5%25-brightgreen)
[![Gitee repo](https://img.shields.io/badge/Gitee-donetframe-red?logo=gitee)](https://gitee.com/robinhoodjim/donetframe)
[![DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/robinhood-jim/donetframe)

[English](./README.md) | 简体中文

## 介绍

**dotnetframe（Robin.Frameset）** 是一个基于 **.NET 8.0** 的通用应用开发基础框架，由个人独立设计编码完成（非 AI 生成代码堆砌）。仓库约 **480 个 C# 源文件 / 5 万余行代码**，划分为 12 个项目、形成从数据访问到网关可观测性的完整闭环。

框架目标很直接：**把企业级开发里重复繁琐的 CRUD 劳动消灭掉**，同时对若干高频业务场景（文件读写、多数据源、动态脚本、服务治理、链路追踪、函数热插拔）做统一抽象，让业务开发者只写业务。

它不是一个 ORM 库，而是一套"单体也能用、微服务也能拆"的基础设施层：

| 能力 | 载体项目 | 说明 |
|------|----------|------|
| ORM / 数据访问 | `Frameset` | 注解驱动的实体映射、Repository、UnitOfWork、多数据库方言 |
| SQL 构造 | `Frameset` | MyBatis 风格 XML Mapper + 链式 SqlBuilder + LINQ 翻译器 |
| 表达式与脚本引擎 | `Frameset` | Roslyn / CS-Script / ClearScript V8 / Jint / Flee 五套引擎可插拔 |
| Office 流式读写 | `Frameset` | 手写 OOXML 流式引擎，百万行 xlsx 与 docx 解析，不依赖 Office |
| 统一文件系统 | `Frameset.Common` | LOCAL / FTP / SFTP / HDFS / S3 / MinIO / OSS / COS / 七牛 一套 API |
| 多格式数据湖读写 | `Frameset.Common` | CSV / JSON / XML / Avro / Parquet / ORC / Arrow / Protobuf / XLSX |
| 消息队列 | `Frameset.Common` | Kafka / RabbitMQ / RocketMQ 生产消费抽象 |
| 大数据组件 | `Frameset.Bigdata` | MongoDB / Cassandra / CouchDB / HBase / Elasticsearch / HugeGraph / etcd |
| API 网关 | `Frameset.Gateway`、`Frameset.NioGateway` | MVC 中间件版与原生 NIO 版两套实现 |
| 服务注册发现 | 两个网关模块 | Consul / Nacos，配置格式兼容 Spring Cloud Gateway |
| 链路追踪 | `Frameset.Tracing` | Harmony + Mono.Cecil 运行时字节码增强，接 OpenTelemetry |
| 无 Serverless | `Frameset.Web` / `Frameset.Serverless` | DLL 动态加载、函数热插拔、注解即接口 |
| 数据挖掘 | `Frameset.Dataming` | ML.NET 与 Weka 双后端聚类/分类 |
| Web 基础 | `Frameset.Web` / `Frameset.WebMvc` | JWT 鉴权、RBAC、权限策略、防重提交、软删除自动填充 |

> 语言占比：C# 99.5%、HTML+Razor 0.4%、CSS 0.1%。许可证：Apache-2.0。

## 目录

- [介绍](#介绍)
- [模块架构](#模块架构)
- [环境要求](#环境要求)
- [快速开始](#快速开始)
- [数据访问层](#数据访问层)
  - [实体映射注解](#实体映射注解)
  - [四层 API 模型](#四层-api-模型)
  - [CRUD 与批量](#crud-与批量)
  - [条件构造器 FilterCondition](#条件构造器-filtercondition)
  - [链式 SqlBuilder 与多表关联](#链式-sqlbuilder-与多表关联)
  - [LINQ 风格查询](#linq-风格查询)
  - [数据库方言](#数据库方言)
  - [事务与 Unit of Work](#事务与-unit-of-work)
  - [多数据源运行时切换](#多数据源运行时切换)
  - [关系映射与级联](#关系映射与级联)
- [进阶能力](#进阶能力)
  - [MyBatis 风格 Mapper](#mybatis-风格-mapper)
  - [脚本引擎与动态类](#脚本引擎与动态类)
  - [IoC 容器](#ioc-容器)
  - [元数据与建表脚本生成](#元数据与建表脚本生成)
  - [逻辑删除与字段自动填充](#逻辑删除与字段自动填充)
  - [安全与 License](#安全与-license)
- [文档与数据湖处理](#文档与数据湖处理)
  - [Excel / Word 流式引擎](#excel--word-流式引擎)
  - [统一文件系统](#统一文件系统)
  - [多格式 Reader / Writer](#多格式-reader--writer)
  - [压缩流与 PDF](#压缩流与-pdf)
  - [消息队列](#消息队列)
  - [大数据组件](#大数据组件)
  - [数据挖掘](#数据挖掘)
- [微服务能力](#微服务能力)
  - [API 网关](#api-网关)
  - [服务注册与发现](#服务注册与发现)
  - [链路追踪](#链路追踪)
  - [Serverless 函数热插拔](#serverless-函数热插拔)
- [Web 基础能力](#web-基础能力)
- [项目结构](#项目结构)
- [依赖矩阵](#依赖矩阵)
- [构建与运行](#构建与运行)
- [许可证](#许可证)

## 模块架构

解 `dotnetframe.sln`，依赖方向自下而上，核心包不反向依赖上层：

```
                    ┌──────────────┐
   Frametest ──────►│              │
   ConsoleTest ────►│  Frameset    │  ← Frameset.Core (ORM/Office/脚本/IoC)
                    └──────┬───────┘
                           │
              ┌────────────┴────────────┐
              ▼                         ▼
      ┌───────────────┐         ┌───────────────┐
      │Frameset.Common│         │ Frameset.Web  │
      └──────┬────────┘         └───────┬───────┘
             │                          │
   ┌─────────┼──────────┐               │
   ▼         ▼          ▼               ▼
┌──────┐ ┌────────┐ ┌─────────┐   ┌──────────────┐
│Bigdat│ │Gateway │ │Dataming │   │Frameset.WebMv│
└──────┘ └────────┘ └─────────┘   └──────────────┘
             │
             ▼
┌──────────────┐  ┌────────────────┐  ┌──────────────┐
│  Tracing     │  │  NioGateway    │  │  Serverless  │
└──────────────┘  └────────────────┘  └──────────────┘
```

| 项目 | 程序集 / 版本 | 职责 | 主要能力 |
|------|---------------|------|----------|
| `Frameset` | `Frameset.Core` 1.3.4 | 核心框架 | 14 个 ORM/IoC 注解、`DAOFactory`、`AdoDao`、7 套方言、`SqlBuilder`、`FilterCondition`、Mapper 解析、6 个脚本引擎入口、`WorkBook`/`Document` 流式 Office、RSA License、机器指纹、`WeakLruDictionary` 等工具 |
| `Frameset.Common` | 1.3.4 | 通用 IO | `IFileSystem` 统一文件系统、10 种数据格式读写器、压缩流编解码、Protobuf 动态 Schema、Kafka/RabbitMQ 生产消费、iText PDF 表单 |
| `Frameset.Web` | 1.3.4 | Web 底座 | RBAC/组织/租户领域模型、JWT + 刷新令牌、`PermissionHandler`、验证码、防重提交、`UnitofWorkAttribute`、软删除字段自动填充、Serverless 中间件、动态函数加载器 |
| `Frameset.WebMvc` |示例应用 | MVC 参考实现 | 用户/角色/资源/组织/员工/租户 Controller+Service、MyBatis mapper、OpenTelemetry 接入、`Program.cs` 完整装配样例 |
| `Frameset.Bigdata` | 1.2.0 | NoSQL/图/搜索 | Cassandra、CouchDB、Elasticsearch、HBase、HugeGraph(Gremlin)、MongoDB、etcd 服务发现、统一 `INoSqlRepository` |
| `Frameset.Gateway` | — | HTTP 网关（中间件版） | `GatewayMiddleware` 路径匹配转发、`GatewayConsulRouterResolver`、Consul/Nacos 配置 Provider、注册 Worker、`/health` 探活 |
| `Frameset.NioGateway` | — | HTTP 网关（原生 NIO 版） | `ConnectionHandler` 直接接管 socket、`AbstractLoadBalancer` 轮询 + 故障实例摘除/恢复、Consul 事件驱动 Watcher |
| `Frameset.Tracing` | — | 无侵入埋点 | `DbOperationHacker`（Harmony Patch）、`ProbeAgentTransformer`（Mono.Cecil IL 改写）、`ProxyDbCommand` 记录 SQL 与参数、OpenTelemetry 导出 |
| `Frameset.Serverless` | — | 函数托管 | 基于 `Frameset.Web` 的 `[ServerlessFunc]` 示例 |
| `Frameset.Dataming` | — | 算法 | ML.NET（DBSCAN/KMeans + 动态 DataView）、Weka 后端（KNN、逻辑回归、线性回归、决策树、时序、EM） |
| `Frametest` | MSTest | 单元测试 | 注解/关系映射、Office 读写、数据文件解析 |
| `ConsoleTest` | Exe | 端到端示例 | JDBC/元数据/脚本/Protobuf/PDF/RSA/etcd/LRU/逆波兰等可运行 Demo |

## 环境要求

- .NET 8 SDK（`net8.0`，`LangVersion` default/latest）
- 平台目标：`AnyCPU` 或 `x64`
- 可选：ClearScript 的 V8 原生库（`Microsoft.ClearScript.V8.Native.*`）用于 JS 引擎；启用 HDFS native 时需 `libhdfs`
- 一个可连接的数据库（MySQL / PostgreSQL / SQL Server / Oracle / DB2 / ClickHouse / Sybase 任选）

## 快速开始

### 1. 准备 `config.yml`

```yaml
appName: demo
mapper: mapper            # MyBatis 风格 XML 目录，自动扫描并注册
etcdHost: http://127.0.0.1:2379   # 可选，配置后自动建立 etcd 客户端
dataSource:
  core:
    host: localhost
    port: 3316
    dbType: Mysql
    userName: root
    password: root
    maxSize: 10
    catalog: vueframe
    verifyMeta: true      # 启动时校验实体与表结构一致性
    options:
      AllowLoadLocalInfile: true
fileSystem:
  fsType: local
  startPath: /tmp/
  ftp.userName: test
  ftp.passwd: test
```

### 2. 初始化（控制台 / 后台服务）

```csharp
using Frameset.Core.Dao;
using Frameset.Core.Mapper;

DAOFactory.DoInit("res:config.yml");   // res: 前缀 = 输出根目录
SqlMapperConfigure.DoInit("mapper");

IAdoDao dao = DAOFactory.GetAdoDao("core");
```

### 3. 初始化（ASP.NET Core）

```csharp
using Frameset.Core.Configuration;
using Frameset.Web.Utils;
using Frameset.Web.Ioc;
using Frameset.Web.Dao.Handler;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpContextAccessor();

// 读取 yaml + 建 DAO + 注册 Mapper + 装配 DbContext
ProjectConfiguration cfg = builder.Services.UsingConfiguration("classpath:config.yml");
builder.Services.AddSingleton(cfg);

// 自定义 IoC：扫描 [Service] / [Repository] 并接管构造函数与 [Resource] 注入
builder.Services.AddCustomIoc();
builder.Services.AddSingleton<IMetaObjectHandler, ColumnAutoFillHandler>();
builder.Services.AddScoped<IUnitofWork, UnitofWork>();

// 让 Controller 也走框架的字段注入
builder.Services.Replace(ServiceDescriptor
    .Transient<IControllerActivator, UniversalAutoWiredControllerActivator>());

var app = builder.Build();
RegServiceContext.SetContext(app.Services);   // 打通静态门面，DbContext/Serverless 从此可取 bean
```

> 完整可运行装配参考 `Frameset.WebMvc/Program.cs`（JWT、验证码、Redis、Serilog、OpenTelemetry、过滤器链一应俱全）。

### 4. 定义实体

```csharp
using Frameset.Core.Annotation;
using Frameset.Core.Common;
using Frameset.Core.Model;

[MappingEntity(TableName = "t_test", Schema = "test", DsName = "core")]
public class TestModel : BaseEntity
{
    [MappingField(IfPrimary = true, IfIncrement = true)]
    public long id { get; set; }

    public string name { get; set; } = string.Empty;

    [MappingField(Field = "create_tm")]
    public DateTimeOffset createTime { get; set; }

    [MappingField(DataType = Constants.MetaType.CLOB)]
    public string lob1 { get; set; } = null!;

    [MappingField(Exist = false)]          // 不参与 SQL
    public int status;

    [ColumnFormula("count(1)")]            // 计算列
    public long total { get; set; }

    [LogicColumn]                          // 逻辑删除列
    public int delFlag { get; set; }
}
```

## 数据访问层

### 实体映射注解

`Frameset/Core/Annotation` 下共 14 个注解，是整个框架的使用入口：

| 注解 | 目标 | 关键属性 | 用途 |
|------|------|----------|------|
| `[MappingEntity]` | class | `TableName` `Schema` `DsName` `IfExplicit` | 表映射，`IfExplicit=true` 时只有显式标注的字段入表 |
| `[MappingField]` | property/field | `Field` `IfPrimary` `IfIncrement` `SequenceName` `IfRequired` `DataType` `Precise` `Scale` `Comment` `Exist` | 列映射、主键自增、序列、精度、虚拟字段 |
| `[ColumnFormula]` | property/field | `Value` | 生成列（select 时以表达式投影） |
| `[LogicColumn]` | property/field | `ValidValue` `InvalidValue` | 逻辑删除列与有效/失效值 |
| `[ManyToOne]` | property | `ParentType` `ColumnName` | 多对一关系 |
| `[OneToMany]` | property | `SubType` `JoinColumn` `Cascade` | 一对多关系，支持 `CascadeType.PERSIST/MERGE/REMOVE/REFRESH/DETACH/ALL` |
| `[ManyToMany]` | property/field | `MiddleType` | 通过中间表的多对多 |
| `[Repository]` | class | `DsName` | 声明仓储并绑定数据源 |
| `[Service]` | class | `LifeTime`（`ServiceLifetime`） | 注册服务，生命周期复用 MS DI 枚举 |
| `[Resource]` | property/field | `ResourceName` | 字段/属性注入 |
| `[AutoInject]` | property/field | `ResourceName` | 嵌套对象图自动装配（配合 `NestedBeanActivator`） |
| `[PreAuthorization]` | method | `Roles` `PermissionKeys` | 方法级前置鉴权 |
| `[ServerlessFunc]` | method | `Value` `AllowMethods` `InitFunc` `InitParameter` | 把一个方法暴露成 HTTP 函数 |
| `[ServerlessParameter]` | parameter | `Value` | Serverless 函数参数名绑定 |

### 四层 API 模型

框架刻意分成四层，业务按需选型：

```
IService<V,P>        业务服务基类，自带 DbContext 与事务语义（ServiceImpl 提供默认实现）
         └── IDbContext（DbContext / LinqDbContext）  会话级上下文，跨表 + 关系映射 + SaveChanges
               └── IAdoDao（AdoDao）                 纯 ADO 执行层，方言 + 连接串 + 批量
```

`DbContext` 由 `DbContextFactory.GetContext("core")` 取得；`LinqDbContext` 是它的 LINQ 子类。

### CRUD 与批量

```csharp
DAOFactory.DoInit("res:config.yml");

IService<TestModel, long> repo =RegServiceContext.GetBean<IService<TestModel, long>>();

// 新增
repo.SaveEntity(model);

// 主键查询
TestModel one = repo.GetById(1L);

// 单字段条件
List<TestModel> list = repo.QueryModelsByField(
    "name", Constants.SqlOperator.LIKE, new object[] { "t" });

// 更新 / 物理删除 / 逻辑删除
repo.UpdateEntity(model);
repo.RemoveEntity(new List<long> { 1, 2 });
repo.RemoveLogic(new List<long> { 3 }, "del_flag", 0);
repo.RemoveByFields("status", Constants.SqlOperator.EQ, new object[] { 0 });

// 原生 SQL / 命名参数
List<Dictionary<string, object>> rows = repo.QueryBySql("select id,name from t_test", []);
List<TestVO> vos = repo.QueryByNamedParameter<TestVO>(
    "select * from t_test where name like @n",
    new Dictionary<string, object> { ["n"] = "t%" });

// 批量插入（走方言的 stream bulk 通道，默认 10000/批）
long n = repo.InsertBatch(bigList, CancellationToken.None);

// 直接接管 DbCommand
repo.ExecuteOperation((dao, cmd) => { /* ... */ });
```

分页：

```csharp
PageQuery query = new(pageSize: 20, currentPage: 4);
query.Parameters["Name"] = "t%";
query.OrderField = "create_time";
query.OrderAsc = false;

PageDTO<TestVO> page = repo.QueryPage<TestVO>(query);          // Mapper 模式
PageDTO<TestModel> selfPage = repo.QueryModelsPage(query);      // 实体模式
var condPage = new FilterCondition().Like("name", "t%");
PageDTO<TestModel> cPage = repo.QueryPageByCondition(query, condPage);  // 条件模式
```

`PageDTO<T>` 携带 `Total` / `PageCount` / 数据列表，可直接返回前端。

### 条件构造器 FilterCondition

`Frameset/Core/Dao/Utils/FilterCondition.cs` 支持 AND/OR 嵌套组合、分组、Having、别名与 Join：

```csharp
// 方式一：实体安全构造器（按属性名反射校验，列名写错直接 Assert 失败）
// AddAnd / AddOr 接收 Action<FilterCondition>，内部可用 Eq / Like / Filter / Or 产子条件
FilterCondition tree = SingleFilterConditionBuilder.NewBuilder<TestModel>()
    .AddEq("status", 1)
    .AddFilter("name", Constants.SqlOperator.LIKE, new object[] { "abc%" })
    .AddFilter("cs_id", Constants.SqlOperator.IN, new object[] { 1, 2, 3 })
    .AddAnd(sub => { sub.Eq("tag", "vip"); })
    .AddOr(sub => { sub.Like("name", "abc"); })
    .SelectParts("id,name,cs_id")
    .GroupBy("cs_id")
    .Having("count(1) > 2")
    .OrderBy("createTime", ascTag: false)
    .Build();

// 方式二：手工组 FilterCondition 对象树
FilterCondition manual = new()
{
    Operator = Constants.SqlOperator.LIKE,
    ColumnName = "name",
    Values = new List<object> { "t%" },
    LinkOper = Constants.LINK_AND
};

// 方式三：前端 JSON 直传（低代码表格 / 万能筛选器场景）
FilterCondition fromJson = SingleFilterConditionBuilder
    .NewBuilder<SysUser>().ParseFromJson(jsonInput).Build();

// 三个消费入口
List<TestModel> r1 = repo.QueryByCondition<TestModel>(tree);
DataTable tab = repo.QueryByConditionWithTab<TestModel>(tree, new PageQuery(100));
List<TestVO> r2 = repo.QueryByFields<TestVO>(new QueryParameter());
```


`LeftArithmetic` / `AllArithmetic` 支持“列与列直接比较”的运算条件（例如 `WHERE a + b > c`、`WHERE left_col != right_col`），这是普通 ORM 较少覆盖的场景。

`Constants.SqlOperator` 提供 `EQ NE GT LT GE LE BT IN NOTIN LIKE LLIKE RLIKE EXISTS NOTEXISTS NOTNULL ISNULL UNION UNIONALL`。

### 链式 SqlBuilder 与多表关联

```csharp
SqlBuilder sb = SqlBuilder.NewBuilder()
    .WithAdo(dao)
    .AliasEntity(typeof(SysUser), "u")
    .AliasEntity(typeof(SysRole), "r")
    .Select("u.id", "u.name")
    .SelectAs("count(1)", "cnt")
    .From(typeof(SysUser))
    .Join("u.id", "r.user_id", Constants.JoinType.LEFT)
    .InSubQuery("u.cs_id", subBuilder)
    .Exists(existsBuilder)
    .Union(other)
    .GroupBy(new[] { "u.id" })
    .Having(havingCond)
    .SelectCase("level", cols, caseDict)   // CASE WHEN 行转列
    .OrderBy(orders)
    .Filter(cond);

string sql = sb.Build();
```

### LINQ 风格查询

`Frameset/Core/Linq` 是一套自研表达式树翻译器（`SqlExpressionVisitor` 约 650 行：`VisitMethodCall` / `VisitMember` / 比较与四则运算符映射 + 函数映射），把 `IQueryable<T>` 直接翻成 SQL，不依赖 EF。入口是 `IAdoDao.Query<T>()`，返回 `CustomQueryable<T> : IQueryable<T>`。

框架另外提供三个“条件式”扩展（`LambdaQueryExtensions`），专门解决动态筛选拼装的痛点：

```csharp
// EmployeeServiceImpl 里的真实写法：筛选条件为空就自动跳过，不必手写 if 拼字符串
IQueryable<Employee> query = GetDao().Query<Employee>()
    .WhereIf(!string.IsNullOrWhiteSpace(dto.Phone),    e => e.ContactPhone.Contains(dto.Phone))
    .WhereIf(!string.IsNullOrWhiteSpace(dto.District), e => e.District.Equals(dto.District))
    .OrderByIf(!string.IsNullOrWhiteSpace(dto.Order),  e => e.CreateTime);

// 分组括号：AND/OR 嵌套
query.AndGroupIf(cond, g => g.Or(a => a.Status == 1).Or(a => a.Type == 2));

// 翻译但不执行，拿到 SQL 与参数（调试 / 审计 / 导出场景）
TranslationResult tr = ((CustomQueryable<SysUser>)q).Translate();

// 分页
PageDTO<TestVO> page = context.QueryPageLinq<TestVO>(new PageQuery(50), q);
```

`LinqDbContext` 在此之上还提供强类型的写操作：

```csharp
int affected = context.Update<SysUser>(u => u.status == 0, u => new SysUser { status = 1 });
int cnt      = context.Count<SysUser>(u => u.name.StartsWith("t"));
int del      = context.DeleteLogic<SysUser>(u => u.id == 9, "status");
```

`CustomQueryProvider.QueryCount` 会统计实际下发到数据库的查询次数，便于排查 N+1。

### 数据库方言

`Frameset/Core/Dao/Meta` 为每个库实现了独立方言（分页语法、引号、类型映射、批量通道、建表脚本、元数据 SQL 全部下沉）：

`MySqlDialect`、`PostgresDialect`、`MssqlDialect`、`OracleDialect`、`DB2Dialect`、`ClickHouseDialect`、`SybaseDialect` —— 由 `DbDialectFactory` 按 `dbType` 选择，公共逻辑在 `AbstractSqlDialect`。

`Constants.DbType` 另声明了 `Informix`、`Greenplum`、`SybaseIq`、`SqlLite`、`Access`、`H2`，可继承 `AbstractSqlDialect` 自行补齐方言。

### 事务与 Unit of Work

```csharp
using IUnitofWork uow = new UnitofWork(dao);
uow.TurnOffAutoCommit();
try
{
    DbTransaction tx = uow.BeginTransaction();
    repo.SaveEntity(a);
    repo.SaveEntity(b);
    uow.Commit();
}
catch
{
    uow.Rollback();
    throw;
}
```

也可在仓储层直接用封装好的模板：

```csharp
int result = RepositoryHelper.ExecuteInTransaction(dao, cmd => cmd.ExecuteNonQuery());
T   value  = RepositoryHelper.ExecuteInTransaction(dao, sql, entity, (cmd, e) => default(T)!);
```

Web 场景更省事 —— 给 Action 加 `[UnitofWork("core")]` 即可，它本身是一个 `IAsyncActionFilter`：自动从 DI 取 `IUnitofWork`、`SetDsName`、关自动提交、开事务，`next()` 之后**根据是否抛异常或返回 4xx/5xx 决定提交还是回滚**，最后还原自动提交状态。也就是说，一个请求里跨多张表、多次 `SaveChanges` 的写入天然原子，业务代码不需要出现任何事务样板。

参考 `Frameset.WebMvc/Controllers/User/SysUserController.cs:68` 的实际用法。

### 多数据源运行时切换

```csharp
repo.ChangeDs("report");   // 切到另一个数据源
var x = repo.QueryBySql("select 1", []);
repo.RestoreDs();          // 还原到默认数据源
```

`AbstractDbContext` 用 `ThreadLocal<string> _temporaryDsName`、`ThreadLocal<bool> _autoCommitStatus`、`ThreadLocal<bool> _submitOnceStatus` 保存线程态，因此同一个 `DbContext` 实例可安全地被多线程共享。`autoCommit` 与 `submitOnce`（一次提交模式）同样可运行时开关。

### 关系映射与级联

关系元数据由 `EntityReflectUtils` 一次性解析并缓存，执行逻辑集中在 `CrudUtils`：

```csharp
[MappingEntity(TableName = "t_order")]
public class Order : BaseEntity
{
    [MappingField(IfPrimary = true, IfIncrement = true)]
    public long id { get; set; }

    [ManyToOne(typeof(Customer), "customer_id")]
    public Customer Customer { get; set; } = null!;
}

// 也可以在上下文里集中登记关系边
context.OneToMany(typeof(Customer), typeof(Order), "Orders", "customer_id", CascadeType.PERSIST);
context.ManyToOne(typeof(Order), "Customer", typeof(Customer));

context.SaveEntity(customer);   // PERSIST/MERGE 级联一并写入 Orders
context.SaveChanges();          // 脏字段跟踪 + 统一 flush
```

`CrudUtils` 按 `IsManyToOne` / `IsOneToMany` 过滤字段并遵循 `CascadeType.PERSIST | MERGE | REMOVE | ALL`，子表随主表一起增删改。`BaseEntity` 自带 `dirtyProperties`（通过 `AddDirtys` 写入）与 `GetSubEntities()`，因此 `SaveChanges()` 是**部分字段更新**而非整行覆盖 —— 这在宽表和并发编辑场景下差别很大。


## 进阶能力

### MyBatis 风格 Mapper

`mapper/*.xml` 支持 `resultMap`、`sql` 片段复用、`include`、`batch`、`script`（`Frameset/Core/Mapper/SqlMapperConfigure` 常量：`select / resultMap / insert / update / batch / include / script / sql`）。

```xml
<?xml version="1.0" encoding="UTF-8"?>
<mapper namespace="Frameset.Test">
    <resultMap id="rsMap1" type="ConsoleTests.Models.TestVO">
        <id     property="Id"         column="id"/>
        <result property="Name"       column="name"/>
        <result property="CsId"       column="cs_id"/>
        <result property="CreateTime" column="create_time"/>
    </resultMap>

    <sql id="sqlpart1">id,name,code_desc,cs_id,create_time,status,tag</sql>

    <select id="select1" resultMap="rsMap1">
        select
        <include refid="sqlpart1"/>
        from t_test where 1=1
        <script lang="js" id="test1">
            var returnstr = "";
            if (query.Name != null)      returnstr += " and name like @Name";
            if (query.CsId   != null)    returnstr += " and cs_id=@CsId";
            returnstr;
        </script>
    </select>

    <insert id="insert1" parameterType="rsMap1" useGeneratedKeys="true" keyProperty="Id">
        insert into t_test (
        <script lang="js" id="test2">
            var returnstr = "";
            if (Name != null) returnstr += "name,";
            returnstr;
        </script>
        ) values (...)
    </insert>
</mapper>
```

```csharp
PageQuery query = new(20, 1) { NameSpace = "Frameset.Test", QueryId = "select1" };
query.Parameters["Name"] = "t%";
PageDTO<TestVO> page = repo.QueryPage<TestVO>(query);

object one = repo.QueryMapper("Frameset.Test", "select1", vo);
int affected = repo.ExecuteMapper("Frameset.Test", "insert1", vo);

// SqlBuilder 与 Mapper 双轨：Mapper 由 Segment 树（SqlSelectSegment / SqlInsertSegment /
// ScriptSegment / IncludeSegment / CompositeSegment …）组装，可被 Tracing 层代理改写
```

### 脚本引擎与动态类

`Frameset/Core/Scripts` 内置 5 套引擎，可按场景选择，并统一围绕 `DataSetColumnMeta` 生成动态类型：

| 入口 | 引擎 | 用途 |
|------|------|------|
| `CSScriptUtils` / `CSScriptExpression` | CS-Script（Roslyn） | C# 脚本编译成 `ScriptRunner<object>`，支持按列元数据构造动态类型 + 缓存 |
| `ClearScriptUtils` | ClearScript V8 | 真 JS 引擎，`Eval(script, map)` 直接吃字段字典 |
| `JintScriptUtils` | Jint / Acornima | 纯托管 JS 解释器，无原生依赖，跨平台友好 |
| `FleeScriptUtils` | Flee | C# 风格表达式，`Compile<T>` 出可复用 `IDynamicExpression` |
| `DynamicClassCreator` | Reflection.Emit | 按列元数据造出动态类/动态字段类，供上面各引擎当强类型宿主 |

典型用法：Mapper 里的 `<script lang="js">` 动态拼 where；Excel 公式列；数据文件的计算列（`AddColumnDefine(name, type, algrithOper, flushOut)`）。

`ReversePolishNotationUtils` 是一个独立的逆波兰表达式求值器，用于不含脚本引擎场景下的四则/逻辑运算。

### IoC 容器

框架不自建容器，而是给 Microsoft.Extensions.DependencyInjection 加了一层"注解 + 嵌套装配"能力：

```csharp
[Service(ServiceLifetime.Singleton)]
public class UserOperService : IUserOperService
{
    [Resource] private ISysUserRepository _userRepository;
    [Resource] private IBaseRepository<SysRole, long> _roleRepository;

    public UserOperService(IAccountService account) { /* 构造注入同样支持 */ }
}
```

关键实现：

- `CustomIocExtensions.AddCustomIoc()` —— 扫描 `[Service]`，取实现类接口注册主接口，其余接口转发；注册前调用 `NestedBeanActivator.PreCompile` 预编译构造委托。
- `NestedBeanActivator` —— 递归创建嵌套依赖图并回填 `[AutoInject]` / `[Resource]` 成员，支持循环依赖检测与逐级销毁。
- `RegServiceContext` —— 静态门面：`ScanServices(typeof(ServiceAttribute))`、`Register`、`GetBean<T>()`、`InjectMembers(instance)`、`IsRegistered`、`DoDispose`，供无法走构造注入的静态入口（如 `DbContext`）取 bean。
- `DependInjectionExtendsion.AddParameterInject<TInterface, TImpl>()` —— 基于 Castle.Core 动态代理挂 `ParameterInjectionInterceptor`，实现方法参数级注入。
- `UniversalAutoWiredControllerActivator` —— 替换 `IControllerActivator`，让 Controller 也享受字段注入。

### 元数据与建表脚本生成

```csharp
// 读元数据（列/表/注释/约束，各方言走各自的 information_schema）
List<ColumnMeta> cols   = DataMetaUtils.GetTableColumns(dao, conn, "t_test");
List<TableMeta>  tables = DataMetaUtils.GetTables(dao, conn);
Dictionary<string,string> comments = DataMetaUtils.GetComment(dao, conn, "t_test");
List<DbConstraint> cons = DataMetaUtils.GetConstraintBySql(dao, conn, "t_test");

// 按实体注解直接吐 CREATE TABLE 脚本（配合 verifyMeta 可做启动期结构校验）
ModelSqlGenerator.GenerateSql(Constants.DbType.Mysql, dialect, File.Create("d:/ddl.sql"));
```

`ColumnMeta` 覆盖 `ColumnName / ColumnType / DataType / PrimaryTag / IncrementTag / SequnceName / Nullable / Comment / Length / Scale / Percise`，可作为数据同步、代码生成、血缘分析的底层输入。

### 逻辑删除与字段自动填充

- `[LogicColumn(ValidValue = 1, InvalidValue = 0)]` + `dao.SetLogicColumn()` / `SetValidValue()` / `SetInvalidValue()`：查询自动追加有效值条件，`RemoveLogic` 转成 `UPDATE`。
- `IMetaObjectHandler` + `ColumnAutoFillHandler`（`Frameset.Web/Dao/Handler`）：创建人、创建时间、更新人、更新时间等在写入前统一填充，实现 MyBatis-Plus 式 MetaObjectHandler 语义。

### 安全与 License

`Frameset/Core/Security`：

- `LicenseUtils.ValidateLicense()` —— 用内嵌 `Frameset.Resources.public.pem` 公钥校验 License 文件签名与有效期；`GenerateDefaultLicense(privateProvider, stream, days)` 供厂商侧签发。
- `RsaUtils`（约 400 行）—— 公私钥生成、PEM/OpenSSL 读取、分段加解密、签名验签。
- `CiperUtils` —— AES/DES 等常用对称加密。
- `MachineUtils` —— 机器码、CPU 序列号、系统序列号、磁盘序列号、真实内网 IP、OS 判定，为 License 绑机提供依据。

## 文档与数据湖处理

### Excel / Word 流式引擎

`Frameset/Office` 是一套**手写的 OOXML 流式实现**（`XMLStreamReader`、`XmlBufferWriter`、`OpcPackage`、`CellEnumerator`、`BodyElementEnumerator`），不引用 NPOI / EPPlus / OpenXML SDK，也不装 Office。

写入（百万行级别，内存恒定）：

```csharp
SheetPropBuilder builder = SheetPropBuilder.NewBuilder();
builder.AddCellProp("名称", "name", Constants.MetaType.STRING, false)
       .AddCellProp("时间", "time", Constants.MetaType.TIMESTAMP, false)
       .AddCellProp("数值1", "dval", Constants.MetaType.DOUBLE, false)
       // 公式列：{P} 会被替换为行号
       .AddCellProp(new ExcelCellProp("diff", "diff", Constants.MetaType.FORMULA, "(D{P}-E{P})/C{P}"));

ExcelSheetProp prop = builder.Build();
using SingleWorkBook wb = new(File.Create("d:/out.xlsx"), true, prop);
wb.MaxRows = 500000;              // 超限自动分 sheet
wb.BeginWrite();

Dictionary<string, object> row = [];
for (int j = 0; j < 1_200_000; j++)
{
    row.Clear();
    row.TryAdd("name", "col" + j);
    row.TryAdd("time", DateTime.Now);
    row.TryAdd("dval", j * 1.5);
    wb.WriteRow(row);             // 也支持 wb.WriteEntity(obj)
}
```

支持两种样式声明：注解式（`[ExcelSheet]` `[ExcelColumn]` `[ExcelColumnIndex]` `[ExcelColumnName]` `[ExcelFormula]`）和 `SheetPropBuilder` 动态式。

读取：`new WorkBook(stream, writeTag:false, prop)` 后 `GetMapEnumerator(sheet, prop)` 逐行吐字典；亦可 `new WorkBook(stream, false, typeof(T))` 直接反序列化为强类型。

数据库直出 Excel —— 一行代码把大结果-stream 成 xlsx：

```csharp
context.DoWithQuery("select * from t_batch_test", [], (reader) =>
{
    using var wb = new SingleWorkBook(new FileStream("d:/out.xlsx", FileMode.Create), true, reader);
    wb.BeginWrite();
    wb.WriteRecords(reader);
}, doRead: false);
```

Word：`new Document(stream)` → `GetEnumerator()` 遍历 `BodyElementEnumerator`，可拿到段落（`ParagraphElement`）、表格（`TableElement`）、运行（`XRunElement`）、样式（`Style`）与图片（`PictureData`）；`OpcPackage` 负责关系解析（`RelationShips`）。

样式原语：`Font` / `Fill` / `Border` / `Alignment` / `CellStyle` / `StyleHolder` / `DataValidation` / `Formula` / `CellAddress` / `CustomProperty`。

### 统一文件系统

`IFileSystem` 抹平本地、远程与对象存储的差异，上层读取器完全不知道文件住在哪。

```csharp
DataCollectionDefine define = DataCollectionBuilder.NewBuilder()
    .FsType(Constants.FileSystemType.S3)
    .Encode("utf-8")
    .WithConfig(new Dictionary<string, string>
    {
        ["s3.endpoint"] = "...", ["s3.accessKey"] = "...", ["s3.secretKey"] = "..."
    })
    .Build();

IFileSystem fs = FileSystemFactory.GetFileSystem(define);

using Stream input = fs.GetInputStream("a/b.parquet");      // 自动识别 .gz/.zip 等压缩后缀
using (var tuple = fs.GetWriter("a/c.csv"))                 // Tuple<Stream, StreamWriter>
{
    tuple.Item2.WriteLine("id,name");
    fs.FinishWrite(tuple.Item1, "a/c.csv");                 // 对象存储在此触发分片合并
}

bool exists = fs.Exist("a/b.parquet");
bool isDir = fs.IsDirectory("a/");
long size = fs.GetStreamSize("a/b.parquet");
List<string> children = fs.List("a/");
fs.Delete("a/tmp");
```

工厂已接入 `LOCAL / FTP / SFTP / HDFS / MINIO / S3 / ALIYUN(OSS) / TENCENTCOS`，另有 `QiniuFileSystem` 实现可直接使用；`FileSystemType` 枚举还预留了 `SMB / BOS / OBS`。

HDFS 同时支持 **WebHDFS（HTTP）** 与 **libhdfs（native）** 两条通道（`HdfsClient` / `LibHdfsClient`），由 `dfs.useWebHdfs` 切换。对象存储侧实现了分片上传流 `UploadPartSupportStream`，以及 S3/COS/OSS/七牛各自的 `OutputStream`，**写入大文件无需本地临时文件**。

连接参数键名集中在 `ResourceConstants`：`ftp.host/userName/password/port`、`sftp.*`、`dfs.baseUrl/userName/token/authType/hostname/port/useWebHdfs`、`fs.reUseCurrent`、`fs.encoding`、`csv.splitter`、`csv.containHeader`、`intput.dateFormat`、`input.timestampFormat`、`output.dateFormat`、`output.timestampFormat`。

### 多格式 Reader / Writer

CSV、JSON（含 JSON Lines）、XML、XLSX、Avro、Parquet、ORC、Arrow、Protobuf —— ARFF 保留枚举位待实现。

```csharp
// 读：统一字典流，压缩文件免解压直读
DataCollectionBuilder builder = DataCollectionBuilder.NewBuilder();
builder.Path("/data/1.json.gz")
       .FsType(Constants.FileSystemType.LOCAL)
       .FileFormat("json");

using (AbstractDataIterator<Dictionary<string, object>> it =
           DataFileImporter.GetDataReader<Dictionary<string, object>>(builder.Build()))
{
    it.SelectColumns(["id", "name", "time"]);
    while (it.MoveNext())
    {
        Dictionary<string, object> kv = it.Current;
    }
}

// 异步枚举 / LINQ 化（ObjectEnumerable<T> : IEnumerable<T>，可直接 LINQ）
DataCollectionDefine define = builder.Build();
foreach (MyDto d in define.GetEnumerable<MyDto>()) { /* ObjectEnumerable<T> : IEnumerable<T> */ }

await foreach (MyDto d in iterator.ReadAsync(define.Path, filterSql: "id > 100")) { }

// 写 Parquet：显式声明 schema（列名、列编码、类型、默认值、必填、日期格式）
DataCollectionBuilder w = DataCollectionBuilder.NewBuilder();
w.Path("/data/1.parquet").FsType(Constants.FileSystemType.LOCAL)
 .AddColumnDefine("id", Constants.MetaType.LONG)
 .AddColumnDefine("name", Constants.MetaType.STRING)
 .AddColumnDefine(new DataSetColumnMeta("time", "time", Constants.MetaType.TIMESTAMP,
                                        null, required: false, dateFormat: "yyyy-MM-dd HH:mm:ss"));

using (AbstractDataWriter<Dictionary<string, object>> writer =
           DataFileExporter.GetDataWriter<Dictionary<string, object>>(w.Build()))
{
    for (int i = 0; i < 1000; i++)
        writer.WriteRecord(new Dictionary<string, object> { ["id"] = i, ["name"] = "v" });
}
```

`Constants.MetaType`：`SHORT INTEGER LONG FLOAT DOUBLE DATE TIMESTAMP STRING BOOLEAN CHAR CLOB BLOB NUMERIC FORMULA`。带 `FORMULA` 的列会在写出前由脚本引擎求值 —— 也就是说这套读写器自带“派生列”能力。

Protobuf 侧提供 `DynamicMessage` / `DynamicSchema` / `MessageDefinition` + `[ProtoNumber]` 注解，可以**不预先生成 .cs 桩代码**、直接按字典读写 protobuf。

### 压缩流与 PDF

`StreamDecoder` / `StreamEncoder` 自动按后缀或显式配置选择算法，覆盖 gzip、bzip2、xz、zstandard、snappy、lz4、LZMA、zip（SharpCompress / SharpZipLib / ZstdSharp / Snappier / K4os / LZMA-SDK）；Parquet 与 Avro 的内嵌 codec 也走同一套。

`ITextPdfFormGenerator`（iText 9）用于按模板填充 PDF 表单域，做报表/合同出件。

### 消息队列

```csharp
// 抽象队列接口：AbstractQueueProducer<T> / AbstractQueueConsumer<T>
// 均以 DataCollectionDefine 承载连接参数（见 ResourceConstants）
DataCollectionBuilder b = DataCollectionBuilder.NewBuilder();
b.ResourceType("kafka")
 .AddConfig(ResourceConstants.KAFKABROKERURL, "localhost:9092")
 .AddConfig(ResourceConstants.KAFKACONSUMERGROUPID, "demo-group")
 .AddConfig(ResourceConstants.KAFKAQUEUENAME, "t_order");

using var producer = new KafkaProducer<Dictionary<string, object>>(b.Build());
producer.SendMessage("t_order", "key-1", payload);          // 返回 bool

using var consumer = new KafkaConsumer<Dictionary<string, object>>(b.Build());
consumer.PoolMessage(msg => Handle(msg));                   // EnableAutoCommit=false，需手动提交位点
```

RabbitMQ 侧参数为 `rabbitmq.host / port / user / passwd / exchange / routingKey / queueName`；RocketMQ 参数（`rocketmq.endpoint / accesskey / sercretkey / topics / groupId / messagegroup`）已在 `ResourceConstants` 中就位。生产者/消费者共享 `MetaDefine`，序列化由 `kafka.serializer` 指定并复用框架的 Protobuf / MessagePack 通道。

### 大数据组件

`Frameset.Bigdata` 用 `INoSqlRepository<V, P>` 收口，接口签名与关系型侧的 `IBaseRepository<V, P>` 刻意保持一致 —— `GetById` / `SaveEntity` / `UpdateEntity` / `RemoveEntity` / `QueryBySql` / `QueryModelsByField` / `QueryModelsPage`。抽象基类 `NoSqlRepository<V, P>` 负责从 `DataCollectionDefine` 取连接配置并校验实体继承 `BaseEntity`，各存储只需覆写 4 个写方法与查询实现。

**这意味着业务代码可以在 MySQL 与 MongoDB / ES 之间平移，只要换掉 Repository 的构造。**

```csharp
var repo = new MongoDbRepository<SysUser>(define);   // define 内含 fsType/resourceType/host
repo.SaveEntity(user);
SysUser u = repo.GetById("65f...");
PageDTO<SysUser> page = repo.QueryModelsPage(new PageQuery(20, 1));
```

| 子模块 | 类 | 客户端 | 说明 |
|--------|----|--------|------|
| `MongoDb` | `MongoDbRepository<V>` | MongoDB.Driver 3.5 | 主键为 `string`，Bson 映射 |
| `Es` | `ElasticRepository<V,P>` | Elastic.Clients.Elasticsearch 9.2 | document/index/search、`QueryBySql` 走原生 JSON DSL |
| `Cassandra` | `CassandraRepository<V,P>` | CassandraCSharpDriver 3.22 | 预编译语句、批量 |
| `CouchDb` | `CouchDbRepository<V>` | `IHttpClientFactory` | 文档 CRUD + `_find` |
| `Hbase` | `HbaseRepository<V,P>` | REST | 表/行读写骨架 |
| `Graph` | `HugeGraphRepository<V,P>` | Gremlin.Net + JanusGraph.Net | `CreateSchema()`、`ExecuteScript()`、`GetEdgeFromVertex()`、`GetRelations()`、`GetGraphTraversal()` |
| `Etcd` | `ServiceDiscovery` | dotnet-etcd | `NewBuilder().WithEndPoint().Build()`、`RegisterInstance(..., takeLeaderShip)`、`GetLeader`、`Watch` |

`Frameset/Core/Raft/EtcdServiceClient` 更进一步提供了 **leader 选举 + lease keep-alive + 分布式 KV**：`Campaign`、`LeaderElectionAsync`、`KeepAlive`、`PutValue`、`Watch`、`GetChildrens`，可直接用来做单机抢占型定时任务。

`Dao/SqlGenUtils` 负责把关系型语义翻译到上述存储（含 `_find` DSL 差异）。

### 数据挖掘

`Frameset.Dataming` 双后端：

- **ML.NET**：`AbstractModeler` → `DbscanModeler`（含手写索引加速与 `DbscanModel`）、`KMeansModeler`；`DynamicDictionaryDataView` 让 `Dictionary<string,object>` 流直接扮演 `IDataView`，因此**数据湖里的 Avro/Parquet 可以零转换喂给训练管线**。
- **Weka（IKVM 桥接 jar）**：`KNNModeler`、`LogisticRegressionModeler`、`LinearRegressionModeler`、`SimpleCartModeler`、`TimeSeriesModeler`、`DBSCANModeler`、`EMClusterModeler`。

配合统一文件系统 + ARFF 格式枚举，可以做到「从 S3 拉 Parquet → 内存转 ARFF → 训练 → 结果写回」。

## 微服务能力

### API 网关

框架给了**两套网关实现**，按需选型：

**① `Frameset.Gateway`（ASP.NET Core 中间件版）** —— 易扩展、可复用 MVC 生态

- `GatewayMiddleware`：按 `PathPattern` 前缀匹配路由，未命中返回 502；`/health` 直接放行做探活。
- `GatewayConsulRouterResolver`：把 `consul://ServiceName` 解析成真实实例地址。
- `StripPrefix` / `PrefixPath` / `AllowMethod` / `QueryParams` 逐项处理，兼容 Spring Cloud Gateway 的常用语义。
- `ServiceRegisterController` + `GatewayRedirectController`：对外提供注册/重定向管理端点。

**② `Frameset.NioGateway`（原生 NIO 版）** —— 无 Kestrel、低开销纯转发

- `GatewayConnectionHandler : ConnectionHandler` 直接接管 `ConnectionContext`，手工解析 HTTP 报文（约 490 行）。
- `NioServerHostedService` 以 `IHostedService` 形式挂进 Host，监听 `ServerPort`。
- `AbstractLoadBalancer`：`GetNextEndpointAsync(serviceName)` 轮询取节点，内置
  `ReportInstanceFailure(endpoint, duration)` 故障标记、`EvictFailedEndpoint` 摘除、`AddNewEndpoint` 回补 —— 一个极简但完整的服务治理闭环。
- `ConsulLoadBalancer` / `NacosLoadBalancer` 两种实现。
- `ConsulEventDrivenWatcher`：事件驱动监听节点上下线，而不是轮询。

网关配置存放于 **Consul KV 或 Nacos 配置中心**（Key 默认 `gateway-config`），由 `ConsulConfigurationProvider` / `NacosConfigurationProvider` + `GatewayConfigurationSource` 读入并热更新（`IOptionsMonitor<GatewayConfig>`），格式与 Spring Cloud Gateway 对齐：

```yaml
serviceId: api-gateway-domain
serviceName: api-gateway
routes:
  - id: order-route
    uri: consul://order-service
    predicates:
      - Path=/api/order/**
    filters: []
    pathPattern: /api/order
    stripPrefix: 1
    allowMethod: [GET, POST]
services:
  - name: order-service
    nodes:
      - { id: n1, address: 10.0.0.11, port: 8081 }
```

### 服务注册与发现

三个注册入口，覆盖不同部署形态：

| 实现 | 机制 |
|------|------|
| `ConsulRegisterWorker` | `IHostedService` 启动即 `Agent.Service.Register`，带 TTL Check，停机反注册 |
| `NacosRegisterWorker` | `INacosNamingService.InstanceRegister` + 心跳 |
| `ServiceDiscovery`（etcd） | `RegisterInstance(serverPath, serverName, electPath, masterPath, takeLeaderShip)`，注册同时可抢主 |

`ConsulEventDrivenWatcher` 与 `NodeChangeEventArgs(ADD / MODIFY / DELETE)` 把上游节点变更推给网关的路由缓存，做到秒级感知。

### 链路追踪

这是框架里最有意思的一块：**不改业务代码、不接 SDK 埋点，靠运行时字节码增强把 DAO 的 SQL 抓出来。**

- `DbOperationHacker.Initialize(httpContextAccessor)`：用 **Harmony** 对 `scanNamespaces` 中登记的方法做 Patch，`BeforeExecute` / `AfterExecuteReader` / `AfterExecuteNonQuery` 三段拦截，把 SQL、参数、耗时、异常挂到当前 `Activity`。
- `ProbeAgentTransformer(enhancedNamespaces)`：用 **Mono.Cecil** 直接改写目标程序集的 IL，适合预编译期插桩。
- `ProbeDbTransformer`：针对 DAO 层做专门增强。
- `Plugins/Datasource`：`ProxyDbConnection` / `ProxyDbCommand` / `ProxySqlDialect` / `CommonDbParameterCollection` —— 装饰器路线，把真实 `DbCommand` 包一层，连第三方库发的 SQL 也能记录。
- `Tracer/DbTracer` + `GlobalTracer`：`ActivitySource("Runtime.Sync.Tracer")`，`StartTrace / EndTrace / FailedTrace`，异常以 `ActivityEvent("exception")` + `exception.type/message/stacktrace` tag 记录。
- 出口通过 **OpenTelemetry**：Console / Zipkin / OTLP 三选（`Frameset.WebMvc/Program.cs` 里有完整 `AddOpenTelemetry().WithTracing(...)` 装配示例，含 AspNetCore 与 Http 客户端自动埋点）。

```csharp
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("Frameset.WebMvc"))
    .WithTracing(t => t
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSource("Runtime.Sync.Tracer")         // Serverless / 动态函数
        .AddSource("Framset.Core.DbTracer")       // DAO 层 span
        .AddSource("Dynamic.Database.Profiler"));
// .AddZipkinExporter(o => o.Endpoint = new Uri("http://localhost:9411/api/v2/spans"))
// .AddOtlpExporter(o => o.Endpoint = new Uri("http://localhost:4317"))
```

注意 `ActivitySource` 的名字必须逐个登记进 `AddSource`，否则 span 会产生但不会被采集 —— 这也是接入时最常踩的坑。

### Serverless 函数热插拔

不新增 Controller、不重启进程，也能对外提供接口。函数签名里的 `IBaseRepository`、`IAdoDao` 等参数由框架自动注入：

```csharp
public class TestService
{
    // 参数按需声明：HttpRequest / HttpResponse / 基础类型 / 仓储接口
    [ServerlessFunc]
    public static object GetRole(HttpRequest request, HttpResponse response,
                                 long id, IBaseRepository<SysRole, long> repository)
    {
        return repository.GetById(id) ?? "NOT FOUND";
    }
}
```

```csharp
app.UseServerless();                     // ServerlessMiddleware，默认前缀 /serverless
                                         // 可用 appsettings 的 serverlessPrefix 覆盖
app.UseMiddleware<SecurityBypassMiddleware>();
```

请求 `GET /serverless/GetRole?id=1` 时，`ServerlessMiddleware` 取出路径尾段作为函数标识，交给 `DynamicFunctionLoader.InvokeFunctionDynamic(request, response, callFunc)`：

- **DLL 热插拔**：`Stream.RegisterFunction(assemblyName)` 在可卸载的 `AssemblyLoadContext(name, isCollectible: true)` 里加载字节流；`UnRegisterFunction(assemblyName)` 卸载并释放。`ServerlessController` 已经把这两个动作做成了 `GET api/Serverless/Register?path=xxx` 与 `.../Remove?path=xxx` 两个管理端点 —— 上传一个 dll 就上线一个新接口，删除即下线，全程不重启。
- **源码热编译**：CS-Script / Roslyn 现场把 C# 文本编成可执行委托，适合规则、报表口径这类高频变动的逻辑。
- **注册表**：`DynamicFunctionLoader` 扫描 `[ServerlessFunc]`（约 290 行），按 `AllowMethods` 校验 HTTP 方法，`InitFunc` + `InitParameter` 保证初始化只跑一次。
- **参数绑定**：`ParameterInjectionInterceptor` + `[ServerlessParameter]` 完成 HTTP 参数到方法入参的映射与类型转换。
- **执行追踪**：函数执行自动接入 `GlobalTracer.StartTrace/EndTrace/FailedTrace`，即热插拔函数也在同一条 trace 上。
- 配套的 `SecurityBypassMiddleware` / `DeChunkerMiddleware` 处理鉴权放行与分块请求体。

## Web 基础能力

`Frameset.Web` 是一套「拿来即用」的企业后台底座，`Frameset.WebMvc` 是它的完整参考实现。

**鉴权与安全**

- JWT Bearer：`AuthController` + `LoginServiceImpl.DoLogin(...)` 校验验证码 → `IPasswordEncoder` 比对口令 → 签发 `JwtSecurityToken`；会话与权限集合落在 Redis（`IConnectionMultiplexer` / `IDatabase`，键如 `user:jwt:{sessionId}`），登出即 `KeyDeleteAsync`。`SwitchTenant(...)` 支持多租户之间切换时无需重登，直接换签 token。
- `JwtBearerEvents.OnMessageReceived` 被扩展，可从 Header / Cookie / Query 取 token。
- `UserAuthenticationHandler` 自定义认证 Handler，`LoginUser`（约 100 行）承载用户、租户、组织、角色与权限集合。
- `PermissionHandler` + `PermissionRequirement`：策略式鉴权，把 `[PreAuthorization(Roles=..., Permissions=...)]` 翻译成 `IAuthorizationRequirement`。
- `LoginFilter` / `RepeatSubmitFilter` + `[RepeatSubmit]` + `RepeatedSubmitCache`：防重复提交（带 TTL 与指纹）。
- `CaptchaController` + `AddCaptcha()`（Lazy.Captcha.Core）：图形验证码。
- `IPasswordEncoder` 两种实现：`BCryptPasswordEncoder`（BCrypt.Net-Next）、`Md5PasswordEncoder`（带盐，兼容存量系统）。
- `IpUtils`（真实 IP 解析）、`CookieUtils`、`SessionExtension`、`SecurityUtils` / `ISecurityUtils`。

**CRUD 快速开发**

```csharp
// 三泛型版：直接绑定业务 Service
public class SysUserController : AbstractController<ISysUserService, SysUser, long> { }

// 两泛型版：无需 Service，纯表 CRUD（内部走 IDbContext + 实体反射）
public class RegionController : AbstractCrudController<Region, long> { }
```

基类已给出 `SaveEntity(object)` / `UpdateEntity(object)` / `GetEntity(P)` / `RemoveEntity(P)` / `RemoveEntities(string ids)` / `QueryPage<T>(PageQuery)` / `QueryModelPage<T>` / `QueryPageLinq<T>` 八个受保护方法，子类通常只需加 `[Route]` + `[HttpGet]/[HttpPost]` 薄薄一层，或补充业务专属动作。`AbstractCrudController` 还会按 `isDefaultColumnModel` 自动把实体字段映射成查询列。

统一返回：`AbstractControllerBase.OutputMsg(object)` / `OutputErrMsg(string)` 产出 `JsonResult`；`CustomJsonConvert`（约 210 行 `JsonConverter`）处理 long 精度丢失、日期格式、空值忽略策略。`WebPageDto` / `PageDTO` 是前后端约定的分页协议，`RouterDto` 负责菜单路由树下发。

**领域模型开箱即用**

| 分组 | 模型 |
|------|------|
| 用户（`Model/User`，11 个） | `SysUser` `SysRole` `SysUserRole` `SysUserOrg` `Employee` `Employer` `SysOrgEmployee` `UserApply` `UserRegister` `SystemNotice` `UserSystemNotice` |
| 组织（`Model/Org`，7 个） | `SysOrg` `Enterprise` `EnterpriseJourney` `TenantInfo` `TenantUser` `TenantUserInvite` `SysResponsibility` |
| 系统（`Model/System`，6 个） | `SysResource` `SysResourceRole` `SysResourceUser` `SysCode` `SysCodeset` `Region` |
| 根目录（2 个） | `AbstractModel` `UserRefreshToken` |

即多租户 + 组织架构 + RBAC 资源权限 + 字典 + 行政区划 + 通知，都已在框架层建好，业务直接继承 `BaseEntity` / `AbstractModel` 即可复用。

`ApplicationContext` 提供当前请求上下文静态访问点；`DynamicFunction` 与 `ServiceCollectionUtil` 是装配辅助。

## 项目结构

```
dotnetframe/
├── dotnetframe.sln
├── LICENSE                         Apache-2.0
├── README.md / README.en.md
│
├── Frameset/                       → 程序集 Frameset.Core (NuGet: Robin.Frameset.Core 1.3.4)
│   ├── Core/
│   │   ├── Annotation/             14 个 ORM / IoC / Serverless 注解
│   │   ├── Common/                 Constants（9 组枚举）, ConvertUtil, CollectionUtil, ResourceConstants
│   │   ├── Configuration/          ProjectConfiguration：yaml 装载、数据源注册、appName/etcdHost
│   │   ├── Context/                AbstractDbContext, DbContext, LinqDbContext, DbContextFactory,
│   │   │                           UnitofWork, RegServiceContext, UpdateEntry, CrudUtils
│   │   ├── Dao/                    DAOFactory, AdoDao, IAdoDao, DaoUtils, DataMetaUtils, MetaObject
│   │   │   ├── Meta/               7 套 SqlDialect + 工厂 + Helper
│   │   │   ├── Handler/            IMetaObjectHandler 前后置钩子
│   │   │   └── Utils/              FilterCondition, SqlUtils, EntityReflectUtils,
│   │   │                           JoinConditionBuilder, EnumerableDataReader, CreateScriptUtils
│   │   ├── Db/                     DbUtils：DbType → ADO Provider 映射
│   │   ├── Exceptions/             17 个语义化异常（Dao/Config/Context/Operation/Web…）
│   │   ├── Extensions/             DependInjectionExtendsion（Castle 动态代理）
│   │   ├── FileSystem/             DataCollectionBuilder / DataCollectionDefine / DataSetColumnMeta
│   │   ├── Hardware/               MachineUtils：机器码/序列号/网卡/IP/OS
│   │   ├── Interceptor/            ParameterInjectionInterceptor
│   │   ├── Ioc/                    CustomIocExtensions, NestedBeanActivator
│   │   ├── Linq/                   SqlExpressionVisitor, CustomQueryable, QueryGroupWrapper
│   │   ├── Mapper/                 SqlMapperConfigure, MapperConfig, ResultMap,
│   │   │                           Segment/(Select|Insert|Update|Delete|Script|Include|Batch…),
│   │   │                           Handler/(SelectHandler, CompositeHandler)
│   │   ├── Model/                  BaseEntity（脏字段 + 子实体）, BaseModel
│   │   ├── Query/                  PageQuery, PageDTO
│   │   ├── Raft/                   EtcdServiceClient：选举 / lease / watch / KV
│   │   ├── Reflect/                AnnotationUtils, ReflectionUtils
│   │   ├── Repo/                   IBaseRepository, BaseRepository, RepositoryBuilder,
│   │   │                           RepositoryHelper, ParameterHelper
│   │   ├── Scripts/                CS-Script / ClearScript V8 / Jint / Flee / DynamicClassCreator
│   │   ├── Security/               LicenseUtils, RsaUtils, CiperUtils
│   │   ├── Service/                IService, ServiceImpl
│   │   ├── Sql/                    SqlBuilder（链式多表构造器）
│   │   └── Utils/                  BeanUtils, ClassUtils, StringUtils, XmlUtils, FileUtil,
│   │                                 ModelSqlGenerator, ReversePolishNotationUtils,
│   │                                 WeakLruDictionary, CommandExecutor, LogUtils, DateTimeUtils
│   ├── Office/                     Excel（WorkBook / WorkSheet / Cell / Row / MapEnumerator /
│   │                               SheetPropBuilder / ExcelSheetProp）+ Word（Document,
│   │                               BodyElementEnumerator）+ Meta（Font/Fill/Border/…）
│   │                               全部基于流式 XML，百万行 xlsx
│   └── Resources/                  configQuery.xml（各方言元数据/约束 SQL）, contenttype.properties, *.pem
│
├── Frameset.Common/               → Robin.Frameset.Common 1.3.4
│   ├── Data/Api/                   DataFileImporter(扩展方法: GetDataReader/GetEnumerable/ReadAsyn),
│   │                               DataFileExporter(GetDataWriter), ObjectEnumerable
│   ├── Data/Reader/                AbstractDataIterator + CSV/JSON/XML/XLSX/Avro/Parquet/ORC/Arrow/Protobuf
│   ├── Data/Writer/                AbstractDataWriter + 同上 9 种写出器
│   ├── Data/Utils/                 AvroUtils, ParquetUtils, ArrowUtils, ProtobufUtils
│   ├── FileSystem/                 IFileSystem, AbstractFileSystem, FileSystemFactory,
│   │                               LocalFileSystem, FtpFileSystem, SftpFileSystem, HDFSFileSystem,
│   │                               StorageConstants, CloudStorage/(S3,MinIO,OSS,COS,Qiniu)+OutputStream,
│   │                               Utils/(HdfsClient, LibHdfsClient 等)
│   ├── Compress/                   StreamDecoder, StreamEncoder
│   ├── Streaming/                  AbstractQueueProducer/Consumer + Kafka + RabbitMQ
│   ├── Protobuf/Utils/             DynamicMessage, DynamicSchema, MessageDefinition
│   ├── Pdf/                        ITextPdfFormGenerator
│   ├── Annotation/                 ProtoNumberAttribute
│   └── Exceptions/                 HdfsException
│
├── Frameset.Bigdata/              → Robin.Frameset.Bigdata 1.2.0
│   ├── MongoDb / Es / Cassandra / CouchDb / Hbase / Graph / Etcd
│   ├── NoSql/                      INoSqlRepository, NoSqlRepository<V,P>
│   └── Dao/                        SqlGenUtils
│
├── Frameset.Web/                  → Robin.Frameset.Web 1.3.4
│   ├── Annotation/                 RepeatSubmitAttribute, UnitofWorkAttribute
│   ├── Controller/                 AbstractController, AbstractControllerBase, AbstractCrudController
│   ├── Dao/Handler/                ColumnAutoFillHandler
│   ├── Filter/                     LoginFilter, RepeatSubmitFilter
│   ├── Handler/                    PermissionHandler, PermissionRequirement, UserAuthenticationHandler
│   ├── Ioc/                        UniversalAutoWiredControllerActivator
│   ├── Middleware/                 ServerlessMiddleware, SecurityBypassMiddleware, DeChunkerMiddleware
│   ├── Model/                      AbstractModel + UserRefreshToken + Org/(7) + System/(6)
│   │                               + User/(11)   → 合计 26 个模型类
│   ├── Services/                   IPasswordEncoder + BCrypt / MD5
│   └── Utils/                      ApplicationContext, DynamicFunctionLoader, DynamicFunction,
│                                   LoginUser, RepeatedSubmitCache, IpUtils, CookieUtils,
│                                   CustomJsonConvert, ServiceCollectionUtil, SessionExtension
│
├── Frameset.WebMvc/               示例 Web 应用（Controllers / Services / Dto / Vo / QueryDto /
│                                   Filter / mapper / Views / config.yml / appsettings.json）
├── Frameset.Gateway/              中间件型网关
├── Frameset.NioGateway/           原生 NIO 型网关
├── Frameset.Tracing/              Hacker / Transformer / Plugins-Datasource / Tracer
├── Frameset.Serverless/           Serverless 示例
├── Frameset.Dataming/             MLNet/(Cluster,Utils) + Weka/(Classifier,Cluster,Utils)
├── Frametest/                     MSTest 单元测试
└── ConsoleTest/                   控制台示例：TestJdbc 308 行 CRUD 全景, TestProtobuf,
                                    TestReflect, TestScriptGen, TestPdf, TestRsa, TestEtcd,
                                    TestWeak(LRU), TestReversePolish, TestSqlParse, TestOffice
```

## 依赖矩阵

| 类别 | 组件 |
|------|------|
| 关系库驱动 | MySqlConnector 2.6.2, Microsoft.Data.SqlClient 6.1.1, Npgsql 7.0.10, Oracle.ManagedDataAccess.Core 23.26.0, Net.IBM.Data.Db2 9.0.0, ClickHouse.Client 7.10.0 |
| NoSQL / 搜索 / 图 | MongoDB.Driver 3.5.2, CassandraCSharpDriver 3.22.0, Elastic.Clients.Elasticsearch 9.2.2, Gremlin.Net 3.8.0, JanusGraph.Net 1.1.0, StackExchange.Redis 2.10.1 |
| 数据格式 | Apache.Arrow 23.0.0, Apache.Avro 1.12.1(+BZip2/Snappy/XZ/Zstandard), Parquet.Net 5.3.0, ApacheOrcDotNet 1.0.0, Google.Protobuf 3.33.2, protobuf-net 3.2.56, MessagePack 3.1.12, Newtonsoft.Json 13.0.4 |
| 压缩 | SharpCompress 0.49.1, SharpZipLib 1.4.2, ZstdSharp.Port 0.8.6, Snappier 1.3.1, K4os.Compression.LZ4.Streams 1.3.8, LZMA-SDK 22.1.1 |
| 文件系统 / 对象存储 | FluentFTP 53.0.2, SSH.NET 2026.0.0, AWSSDK.S3 4.0.x, Minio 5.0.2, Aliyun.OSS.SDK.NetCore 2.14.1, Tencent.QCloud.Cos.Sdk 5.4.49, Qiniu 8.7.0 |
| 消息队列 | Confluent.Kafka 2.12.0, RabbitMQ.Client 7.2.0, RocketMQ.Client 5.1.0 |
| 脚本引擎 | Microsoft.CodeAnalysis.CSharp.Scripting 4.10, CS-Script 4.8.16, Microsoft.ClearScript.V8 7.5, Jint 4.10.1, Flee 2.0.0 |
| IoC / AOP | Autofac 8.4.0, Castle.Core 5.2.1 |
| 字节码 / 运行时增强 | Mono.Cecil 0.11.6, Lib.Harmony 2.4.2 |
| 服务治理 | Consul 1.8.0, nacos-sdk-csharp 1.3.10, dotnet-etcd 7.2.0 |
| 可观测性 | OpenTelemetry 1.17.0（Console / Zipkin / OTLP / AspNetCore / Http）, Serilog 4.3.0 |
| 容错 | Polly.Core 8.6.6 |
| 安全 | BouncyCastle.Cryptography 2.7.0, BCrypt.Net-Next 4.0.3, Microsoft.IdentityModel.* 7.7.1, System.IdentityModel.Tokens.Jwt |
| 文档 / PDF | itext 8/9 + itext.bouncy-castle-adapter + itext.font-asian |
| 算法 | Microsoft.ML 5.0.0, Microsoft.ML.DataView 5.0.0,（Weka 走 IKVM，已在 csproj 中注释保留） |
| 其他 | YamlDotNet 16.3.0, SqlParserCS 0.6.5, ExtendedNumerics.BigDecimal 3001.1, Lazy.Captcha.Core 2.2.4, Obfuscar 2.2.50 |

> 注：大部分 `PackageReference` 标了 `PrivateAssets="All"`，即包引用**不会传染到下游工程** —— 使用者需在自己的 csproj 里显式声明实际用到的 DB 驱动/存储 SDK。这是刻意的设计，避免框架传递性拖入几十兆无关依赖。

## 构建与运行

Windows 下开发（部分 Demo 路径写作 `d:/`、`f:/`），Linux 亦可编译核心库。

```bash
git clone https://gitee.com/robinhoodjim/donetframe.git
cd donetframe

dotnet restore dotnetframe.sln
dotnet build dotnetframe.sln -c Release

# 单元测试（MSTest）
dotnet test Frametest/Frametest.csproj

# 跑一个完整 CRUD Demo
#   1) 改 ConsoleTest/config.yml 的 host/port/user/password/catalog
#   2) 打开 ConsoleTest/Program.cs，取消注释 DoAdoTest();
dotnet run --project ConsoleTest

# 起示例站点（需 MySQL + Redis）
dotnet run --project Frameset.WebMvc

# 起网关（需 Consul 或 Nacos，配置放在 KV 的 gateway-config）
dotnet run --project Frameset.NioGateway
```

**Release 构建会自动跑 Obfuscar 混淆**（`Frameset/Obfuscar.xml`、`Frameset.Common/Obfuscar.xml` 通过 `PostBuild` Target 触发），产出物在 `$(OutputPath)/Obfuscar/` 并回拷覆盖原 dll。调试请在 Debug 配置下进行，否则堆栈符号会被混淆掉。

**接入顺序建议**：`Robin.Frameset.Core` → `Robin.Frameset.Common`（需要文件/数据湖能力）→ `Robin.Frameset.Web`（需要 Web 底座）→ `Robin.Frameset.Bigdata`（需要 NoSQL）。

## 许可证

Apache License 2.0，详见 [LICENSE](./LICENSE)。

本项目为个人独立开发，框架代码基本不含 AI 生成内容，长期演进中。欢迎提交 Issue 与 Pull Request。
