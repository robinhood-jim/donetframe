# dotnetframe 

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)
![Platform](https://img.shields.io/badge/Platform-AnyCPU%20%7C%20x64-lightgrey)
![Language](https://img.shields.io/badge/C%23-99.5%25-brightgreen)
[![Gitee repo](https://img.shields.io/badge/Gitee-donetframe-red?logo=gitee)](https://gitee.com/robinhoodjim/donetframe)
[![DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/robinhood-jim/donetframe)

简体中文 | [English](./README.zh.md)

## Introduction

**dotnetframe (Robin.Frameset)** is a general-purpose application framework for **.NET 8.0**, designed and hand-written end to end by a single author — the codebase is essentially not AI-generated filler. It spans **12 projects, ~480 C# source files and 50,000+ lines**, and covers everything from data access to gateway-level observability.

The goal is blunt: **delete the repetitive CRUD grunt work of enterprise development**, while abstracting a set of high-frequency infrastructure concerns (file IO, multi-datasource, dynamic scripting, service governance, distributed tracing, function hot-swapping) behind one coherent API surface.

It is not an ORM library. It is an infrastructure layer that you can start with as a monolith and later split into services:

| Capability | Project | Notes |
|------------|---------|-------|
| ORM / data access | `Frameset` | Annotation-driven mapping, Repository, UnitOfWork, 7 database dialects |
| SQL construction | `Frameset` | MyBatis-style XML mappers + fluent `SqlBuilder` + LINQ translator |
| Expression & script engines | `Frameset` | Roslyn / CS-Script / ClearScript V8 / Jint / Flee — pluggable |
| Streaming Office IO | `Frameset` | Hand-written OOXML engine: million-row xlsx, docx parsing, no Office required |
| Unified file system | `Frameset.Common` | One API over LOCAL / FTP / SFTP / HDFS / S3 / MinIO / OSS / COS / Qiniu |
| Data-lake formats | `Frameset.Common` | CSV / JSON / XML / Avro / Parquet / ORC / Arrow / Protobuf / XLSX readers & writers |
| Message queues | `Frameset.Common` | Kafka / RabbitMQ / RocketMQ abstractions |
| Big-data stores | `Frameset.Bigdata` | MongoDB / Cassandra / CouchDB / HBase / Elasticsearch / HugeGraph / etcd |
| API gateway | `Frameset.Gateway`, `Frameset.NioGateway` | Middleware-based and raw-NIO variants |
| Service registry | both gateways | Consul / Nacos, config format compatible with Spring Cloud Gateway |
| Distributed tracing | `Frameset.Tracing` | Runtime IL enhancement via Harmony + Mono.Cecil, exports via OpenTelemetry |
| Serverless | `Frameset.Web` / `Frameset.Serverless` | Collectible-assembly DLL loading, annotation-to-endpoint |
| Data mining | `Frameset.Dataming` | ML.NET and Weka backends |
| Web foundation | `Frameset.Web` / `Frameset.WebMvc` | JWT, RBAC, policy auth, duplicate-submit guard, audit auto-fill |

> Language mix: C# 99.5%, HTML+Razor 0.4%, CSS 0.1%. License: Apache-2.0.

## Table of Contents

- [Introduction](#introduction)
- [Module Architecture](#module-architecture)
- [Requirements](#requirements)
- [Quick Start](#quick-start)
- [Data Access](#data-access)
  - [Mapping annotations](#mapping-annotations)
  - [The four API layers](#the-four-api-layers)
  - [CRUD and bulk](#crud-and-bulk)
  - [FilterCondition](#filtercondition)
  - [Fluent SqlBuilder and joins](#fluent-sqlbuilder-and-joins)
  - [LINQ-style queries](#linq-style-queries)
  - [Dialects](#dialects)
  - [Transactions and Unit of Work](#transactions-and-unit-of-work)
  - [Runtime datasource switching](#runtime-datasource-switching)
  - [Object relations and cascade](#object-relations-and-cascade)
- [Advanced](#advanced)
  - [MyBatis-style mappers](#mybatis-style-mappers)
  - [Script engines and dynamic types](#script-engines-and-dynamic-types)
  - [IoC container](#ioc-container)
  - [Metadata and DDL generation](#metadata-and-ddl-generation)
  - [Logic delete and auto-fill](#logic-delete-and-auto-fill)
  - [Security and licensing](#security-and-licensing)
- [Documents and Data Lake](#documents-and-data-lake)
  - [Streaming Excel / Word engine](#streaming-excel--word-engine)
  - [Unified file system](#unified-file-system)
  - [Multi-format readers and writers](#multi-format-readers-and-writers)
  - [Compression and PDF](#compression-and-pdf)
  - [Message queues](#message-queues)
  - [Big-data stores](#big-data-stores)
  - [Data mining](#data-mining)
- [Microservice Capabilities](#microservice-capabilities)
  - [API gateway](#api-gateway)
  - [Service registration and discovery](#service-registration-and-discovery)
  - [Distributed tracing](#distributed-tracing)
  - [Serverless function hot-swapping](#serverless-function-hot-swapping)
- [Web Foundation](#web-foundation)
- [Project Layout](#project-layout)
- [Dependency Matrix](#dependency-matrix)
- [Build and Run](#build-and-run)
- [License](#license)

## Module Architecture

From `dotnetframe.sln`. Dependencies point upward only — no core package references a higher layer.

```
                    ┌──────────────┐
   Frametest ──────►│              │
   ConsoleTest ────►│  Frameset    │  ← Frameset.Core (ORM / Office / scripting / IoC)
                    └──────┬───────┘
                           │
              ┌────────────┴────────────┐
              ▼                         ▼
      ┌───────────────┐         ┌───────────────┐
      │Frameset.Common│         │ Frameset.Web  │
      └──────┬────────┘         └───────┬───────┘
             │                          │
   ┌─────────┼──────────┐               ▼
   ▼         ▼          ▼         ┌──────────────┐
┌────────┐┌────────┐┌─────────┐   │Frameset.WebMv│
│Bigdata ││Gateway ││Dataming │   └──────────────┘
└────────┘└────────┘└─────────┘
             │
             ▼
┌──────────────┐  ┌────────────────┐  ┌──────────────┐
│  Tracing     │  │  NioGateway    │  │  Serverless  │
└──────────────┘  └────────────────┘  └──────────────┘
```

| Project | Assembly / version | Responsibility | Highlights |
|---------|--------------------|----------------|------------|
| `Frameset` | `Frameset.Core` 1.3.4 | Core framework | 14 annotations, `DAOFactory`, `AdoDao`, 7 dialects, `SqlBuilder`, `FilterCondition`, mapper parser, 6 script entry points, streaming `WorkBook`/`Document`, RSA licensing, machine fingerprinting, `WeakLruDictionary` |
| `Frameset.Common` | 1.3.4 | Universal IO | `IFileSystem`, 10 data-format readers/writers, compression codecs, dynamic Protobuf schemas, Kafka/RabbitMQ producers & consumers, iText PDF forms |
| `Frameset.Web` | 1.3.4 | Web foundation | RBAC / org / tenant domain models, JWT, `PermissionHandler`, captcha, duplicate-submit guard, `UnitofWorkAttribute`, audit auto-fill, serverless middleware, dynamic function loader |
| `Frameset.WebMvc` | sample app | Reference implementation | User/role/resource/org/employee/tenant controllers + services, MyBatis mapper, OpenTelemetry wiring, full `Program.cs` composition |
| `Frameset.Bigdata` | 1.2.0 | NoSQL / graph / search | Cassandra, CouchDB, Elasticsearch, HBase, HugeGraph (Gremlin), MongoDB, etcd discovery, common `INoSqlRepository` |
| `Frameset.Gateway` | — | HTTP gateway (middleware) | `GatewayMiddleware`, `GatewayConsulRouterResolver`, Consul/Nacos config providers, registration workers, `/health` |
| `Frameset.NioGateway` | — | HTTP gateway (raw NIO) | `ConnectionHandler` socket ownership, `AbstractLoadBalancer` with failure reporting + ejection + re-add, Consul event watcher |
| `Frameset.Tracing` | — | Zero-instrumentation probing | `DbOperationHacker` (Harmony patches), `ProbeAgentTransformer` (Mono.Cecil IL rewrite), `ProxyDbCommand` capturing SQL + parameters, OpenTelemetry export |
| `Frameset.Serverless` | — | Function hosting | `[ServerlessFunc]` example on top of `Frameset.Web` |
| `Frameset.Dataming` | — | Algorithms | ML.NET (DBSCAN/KMeans + dynamic `IDataView`), Weka backend (KNN, logistic/linear regression, CART, time series, EM) |
| `Frametest` | MSTest | Unit tests | Annotation/relation mapping, Office IO, data-file parsing |
| `ConsoleTest` | Exe | Runnable demos | `TestJdbc` (308 lines of end-to-end CRUD), Protobuf, reflection, script gen, PDF, RSA, etcd, LRU, RPN, SQL parsing, Office |

## Requirements

- .NET 8 SDK (`net8.0`)
- Target platform: `AnyCPU` or `x64`
- Optional: ClearScript V8 native packages (`Microsoft.ClearScript.V8.Native.*`) when the JS engine is used; `libhdfs` when the native HDFS client is used
- A reachable database (MySQL / PostgreSQL / SQL Server / Oracle / DB2 / ClickHouse / Sybase)

## Quick Start

### 1. `config.yml`

```yaml
appName: demo
mapper: mapper                    # MyBatis-style XML directory, auto-scanned
etcdHost: http://127.0.0.1:2379   # optional; creates the etcd client when present
dataSource:
  core:
    host: localhost
    port: 3316
    dbType: Mysql
    userName: root
    password: root
    maxSize: 10
    catalog: vueframe
    verifyMeta: true              # validate entities against table metadata at startup
    options:
      AllowLoadLocalInfile: true
fileSystem:
  fsType: local
  startPath: /tmp/
  ftp.userName: test
  ftp.passwd: test
```

### 2. Console / background bootstrap

```csharp
using Frameset.Core.Dao;
using Frameset.Core.Mapper;

DAOFactory.DoInit("res:config.yml");   // "res:" resolves to the output directory
SqlMapperConfigure.DoInit("mapper");

IAdoDao dao = DAOFactory.GetAdoDao("core");
```

### 3. ASP.NET Core bootstrap

```csharp
using Frameset.Core.Configuration;
using Frameset.Web.Utils;
using Frameset.Web.Ioc;
using Frameset.Web.Dao.Handler;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpContextAccessor();

// load yaml + build DAOs + register mappers + wire DbContext
ProjectConfiguration cfg = builder.Services.UsingConfiguration("classpath:config.yml");
builder.Services.AddSingleton(cfg);

// annotation-driven IoC: scans [Service] / [Repository], handles ctors and [Resource]
builder.Services.AddCustomIoc();
builder.Services.AddSingleton<IMetaObjectHandler, ColumnAutoFillHandler>();
builder.Services.AddScoped<IUnitofWork, UnitofWork>();

// let controllers participate in field injection too
builder.Services.Replace(ServiceDescriptor
    .Transient<IControllerActivator, UniversalAutoWiredControllerActivator>());

var app = builder.Build();
RegServiceContext.SetContext(app.Services);   // enables the static service locator
```

> `Frameset.WebMvc/Program.cs` is a complete, working composition: JWT, captcha, Redis, Serilog, OpenTelemetry, filter pipeline, CORS, health checks.

### 4. Declare an entity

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

    [MappingField(Exist = false)]          // never emitted into SQL
    public int status;

    [ColumnFormula("count(1)")]            // computed column
    public long total { get; set; }

    [LogicColumn]                          // soft-delete column
    public int delFlag { get; set; }
}
```

## Data Access

### Mapping annotations

14 annotations live in `Frameset/Core/Annotation` and form the framework's entry surface:

| Annotation | Target | Key properties | Purpose |
|------------|--------|----------------|---------|
| `[MappingEntity]` | class | `TableName` `Schema` `DsName` `IfExplicit` | Table mapping; `IfExplicit=true` maps only explicitly annotated members |
| `[MappingField]` | property/field | `Field` `IfPrimary` `IfIncrement` `SequenceName` `IfRequired` `DataType` `Precise` `Scale` `Comment` `Exist` | Column mapping, PK/identity, sequence, precision, transient field |
| `[ColumnFormula]` | property/field | `Value` | Formula column projected on select |
| `[LogicColumn]` | property/field | `ValidValue` `InvalidValue` | Soft-delete column and its sentinel values |
| `[ManyToOne]` | property | `ParentType` `ColumnName` | Many-to-one relation |
| `[OneToMany]` | property | `SubType` `JoinColumn` `Cascade` | One-to-many; `CascadeType.PERSIST/MERGE/REMOVE/REFRESH/DETACH/ALL` |
| `[ManyToMany]` | property/field | `MiddleType` | Many-to-many through a join entity |
| `[Repository]` | class | `DsName` | Declares a repository bound to a datasource |
| `[Service]` | class | `LifeTime` (`ServiceLifetime`) | Registers a service, reusing MS DI lifetime semantics |
| `[Resource]` | property/field | `ResourceName` | Field/property injection |
| `[AutoInject]` | property/field | `ResourceName` | Nested object-graph assembly via `NestedBeanActivator` |
| `[PreAuthorization]` | method | `Roles` `PermissionKeys` | Method-level pre-authorization |
| `[ServerlessFunc]` | method | `Value` `AllowMethods` `InitFunc` `InitParameter` | Expose a method as an HTTP function |
| `[ServerlessParameter]` | parameter | `Value` | Binds an HTTP parameter to a function argument |

### The four API layers

The framework deliberately exposes four layers; pick the one that matches your task:

```
IService<V,P>          service base with DbContext + transaction semantics (ServiceImpl = default impl)
         └── IDbContext (DbContext / LinqDbContext)  session scope, cross-table + relations + SaveChanges
               └── IAdoDao (AdoDao)                  pure ADO execution: dialect, connection string, bulk
```

Obtain a context via `DbContextFactory.GetContext("core")`; `LinqDbContext` is the LINQ-capable subclass.

### CRUD and bulk

```csharp
DAOFactory.DoInit("res:config.yml");

IService<TestModel, long> repo =RegServiceContext.GetBean<IService<TestModel, long>>();

// insert 
repo.SaveEntity(model);

// primary-key fetch
TestModel one = repo.GetById(1L);

// single-field condition
List<TestModel> list = repo.QueryModelsByField(
    "name", Constants.SqlOperator.LIKE, new object[] { "t" });

// update / hard delete / soft delete
repo.UpdateEntity(model);
repo.RemoveEntity(new List<long> { 1, 2 });
repo.RemoveLogic(new List<long> { 3 }, "del_flag", 0);
repo.RemoveByFields("status", Constants.SqlOperator.EQ, new object[] { 0 });

// raw SQL and named parameters
List<Dictionary<string, object>> rows = repo.QueryBySql("select id,name from t_test", []);
List<TestVO> vos = repo.QueryByNamedParameter<TestVO>(
    "select * from t_test where name like @n",
    new Dictionary<string, object> { ["n"] = "t%" });

// bulk insert (dialect-specific stream channel, 10000 rows per batch by default)
long n = repo.InsertBatch(bigList, CancellationToken.None);

// take over the DbCommand yourself
repo.ExecuteOperation((dao, cmd) => { /* ... */ });
```

`RepositoryBuilder` also lets you swap the persistence strategy entirely:

```csharp
new RepositoryBuilder<SysUser, long>()
    .SaveFunction(u => MyAudit.Insert(u))
    .UpdateFunction(u => MyAudit.Update(u))
    .DeleteFunc(ids => MyAudit.Remove(ids))
    .TransctionManager(conn => conn.BeginTransaction())
    .Build();
```

Paging:

```csharp
PageQuery query = new(pageSize: 20, currentPage: 4);
query.Parameters["Name"] = "t%";
query.OrderField = "create_time";
query.OrderAsc = false;

PageDTO<TestVO> page = repo.QueryPage<TestVO>(query);              // mapper mode
PageDTO<TestModel> selfPage = repo.QueryModelsPage(query);          // entity mode
PageDTO<TestModel> cPage = repo.QueryPageByCondition(query, cond);  // condition mode
```

`PageDTO<T>` carries `Total`, `PageCount` and the data list — returned to the frontend as-is.

### FilterCondition

`Frameset/Core/Dao/Utils/FilterCondition.cs` supports nested AND/OR, grouping, HAVING, aliases and joins, plus column-to-column arithmetic (`LeftArithmetic` / `AllArithmetic`) that most ORMs cannot express:

```csharp
// entity-safe builder: property names are validated by reflection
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

// hand-built condition tree
FilterCondition manual = new()
{
    Operator = Constants.SqlOperator.LIKE,
    ColumnName = "name",
    Values = new List<object> { "t%" },
    LinkOper = Constants.LINK_AND
};

// directly from a frontend JSON payload (ad-hoc table filtering / low-code grids)
FilterCondition fromJson = SingleFilterConditionBuilder
    .NewBuilder<SysUser>().ParseFromJson(jsonInput).Build();

List<TestModel> r1 = repo.QueryByCondition<TestModel>(tree);
DataTable tab = repo.QueryByConditionWithTab<TestModel>(tree, new PageQuery(100));
List<TestVO> r2 = repo.QueryByFields<TestVO>(new QueryParameter());
```

`Constants.SqlOperator` covers `EQ NE GT LT GE LE BT IN NOTIN LIKE LLIKE RLIKE EXISTS NOTEXISTS NOTNULL ISNULL UNION UNIONALL`.

`QueryParameter` adds `SelectColumns`, `NewColumns`, `GroupBy`, `Having`, `OrderBy` and `Parameters` for projection-heavy aggregate reads.

### Fluent SqlBuilder and joins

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
    .NotInSubQuery("u.dept_id", exclBuilder)
    .Exists(existsBuilder)
    .Union(other)
    .GroupBy(new[] { "u.id" })
    .Having(havingCond)
    .SelectCase("level", cols, caseDict)   // CASE WHEN pivot
    .OrderBy(orders)
    .Filter(cond);

string sql = sb.Build();
```

`JoinType` supports `INNER / LEFT / RIGHT / FULLOUTTER`. For multi-table filtering, `JoinConditionBuilder.NewBuilder(entityAliasMap)` builds qualified conditions against an alias map (`AddEq`, `AddFilter`, `And`, `Or`, `Build`) so a single predicate can address columns of different entities without string concatenation.

### LINQ-style queries

`Frameset/Core/Linq` is a self-written expression-tree translator (`SqlExpressionVisitor`, ~650 lines: `VisitMethodCall`, `VisitMember`, comparison and arithmetic operator mapping, function mapping) that turns `IQueryable<T>` into SQL with no EF dependency. The entry point is `IAdoDao.Query<T>()`, returning `CustomQueryable<T> : IQueryable<T>`.

Three conditional composition extensions (`LambdaQueryExtensions`) remove the usual `if`-sprawl of dynamic filtering:

```csharp
// the real pattern from EmployeeServiceImpl: skip the predicate when the filter is empty
IQueryable<Employee> query = GetDao().Query<Employee>()
    .WhereIf(!string.IsNullOrWhiteSpace(dto.Phone),    e => e.ContactPhone.Contains(dto.Phone))
    .WhereIf(!string.IsNullOrWhiteSpace(dto.District), e => e.District.Equals(dto.District))
    .OrderByIf(!string.IsNullOrWhiteSpace(dto.Order),  e => e.CreateTime);

// grouped parentheses: AND/OR nesting
query.AndGroupIf(cond, g => g.Or(a => a.Status == 1).Or(a => a.Type == 2));

// translate without executing — useful for debugging, auditing, export
TranslationResult tr = ((CustomQueryable<SysUser>)q).Translate();

// paging
PageDTO<TestVO> page = context.QueryPageLinq<TestVO>(new PageQuery(50), q);
```

`LinqDbContext` adds strongly-typed writes:

```csharp
int affected = context.Update<SysUser>(u => u.status == 0, u => new SysUser { status = 1 });
int cnt      = context.Count<SysUser>(u => u.name.StartsWith("t"));
int del      = context.DeleteLogic<SysUser>(u => u.id == 9, "status");
```

`CustomQueryProvider.QueryCount` tracks how many queries actually hit the database, which makes N+1 patterns easy to spot.

### Dialects

`Frameset/Core/Dao/Meta` implements a separate dialect per engine — paging syntax, quoting, type mapping, bulk channel, DDL script and metadata SQL all live there:

`MySqlDialect`, `PostgresDialect`, `MssqlDialect`, `OracleDialect`, `DB2Dialect`, `ClickHouseDialect`, `SybaseDialect`. `DbDialectFactory` selects by `dbType`; shared logic is in `AbstractSqlDialect`.

`Constants.DbType` additionally declares `Informix`, `Greenplum`, `SybaseIq`, `SqlLite`, `Access`, `H2` — extend `AbstractSqlDialect` to add the dialect.

### Transactions and Unit of Work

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

Template helpers exist in `RepositoryHelper`:

```csharp
int result = RepositoryHelper.ExecuteInTransaction(dao, cmd => cmd.ExecuteNonQuery());
T   value  = RepositoryHelper.ExecuteInTransaction(dao, sql, entity, (cmd, e) => default(T)!);
```

In ASP.NET Core, just annotate the action with `[UnitofWork("core")]`. The attribute itself is an `IAsyncActionFilter`: it resolves `IUnitofWork` from DI, sets the datasource, disables autocommit, opens a transaction, and after `next()` **commits or rolls back based on whether an exception was thrown or the result status is 4xx/5xx**, then restores autocommit. Multi-table writes inside one request become atomic with zero transaction boilerplate.

See `Frameset.WebMvc/Controllers/User/SysUserController.cs:68` for actual usage.

### Runtime datasource switching

```csharp
repo.ChangeDs("report");   // route to another datasource
var x = repo.QueryBySql("select 1", []);
repo.RestoreDs();          // back to the default
```

`AbstractDbContext` keeps per-thread state in `ThreadLocal<string> _temporaryDsName`, `ThreadLocal<bool> _autoCommitStatus` and `ThreadLocal<bool> _submitOnceStatus`, so one `DbContext` instance is safe to share across threads. `autoCommit` and `submitOnce` (single-submit mode) are likewise togglable at runtime.

### Object relations and cascade

Relation metadata is resolved once by `EntityReflectUtils` and cached, then executed by `CrudUtils`:

```csharp
[MappingEntity(TableName = "t_order")]
public class Order : BaseEntity
{
    [MappingField(IfPrimary = true, IfIncrement = true)]
    public long id { get; set; }

    [ManyToOne(typeof(Customer), "customer_id")]
    public Customer Customer { get; set; } = null!;
}

// register the edge explicitly when you prefer it centralised
context.OneToMany(typeof(Customer), typeof(Order), "Orders", "customer_id", CascadeType.PERSIST);
context.ManyToOne(typeof(Order), "Customer", typeof(Customer));

context.SaveEntity(customer);   // cascade PERSIST/MERGE writes Orders too
context.SaveChanges();          // dirty-tracking + deferred flush
```

`CrudUtils` filters fields by `IsManyToOne` / `IsOneToMany` and honours `CascadeType.PERSIST | MERGE | REMOVE | ALL`, so child rows are inserted/updated/deleted with the parent. `BaseEntity` keeps `dirtyProperties` (populated via `AddDirtys`) and `GetSubEntities()`, which gives `SaveChanges()` partial-update semantics instead of rewriting every column.

## Advanced

### MyBatis-style mappers

`mapper/*.xml` supports `resultMap`, reusable `sql` fragments, `include` and `script` — `SqlMapperConfigure` recognises `select / resultMap / insert / update / batch / include / script / sql`.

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
            if (query.Name != null)   returnstr += " and name like @Name";
            if (query.CsId != null)   returnstr += " and cs_id=@CsId";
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
```

Mappers and `SqlBuilder` are two tracks over the same engine: XML compiles into a segment tree (`SqlSelectSegment`, `SqlInsertSegment`, `SqlUpdateSegment`, `SqlDeleteSegment`, `SqlBatchSegement`, `ScriptSegment`, `IncludeSegment`, `SqlConstantSegment`, `CompositeSegment`) handled by `SelectHandler` / `CompositeHandler`. Because SQL is assembled from segments rather than strings, the tracing layer can wrap or rewrite it safely.

`Frameset/Resources/configQuery.xml` holds the per-dialect metadata queries (constraints, columns, comments) and ships as an embedded resource, together with `contenttype.properties` for extension→MIME resolution.

### Script engines and dynamic types

`Frameset/Core/Scripts` wires five engines around a shared `DataSetColumnMeta` model:

| Entry class | Engine | Use |
|-------------|--------|-----|
| `CSScriptUtils` / `CSScriptExpression` | CS-Script (Roslyn) | Compiles C# into a cached `ScriptRunner<object>`; builds a dynamic host type from column metadata |
| `ClearScriptUtils` | ClearScript V8 | Real JS engine, `Eval(script, map)` over a field dictionary |
| `JintScriptUtils` | Jint / Acornima | Fully managed JS interpreter, no native dependency, cross-platform |
| `FleeScriptUtils` | Flee | C#-style expressions, `Compile<T>` yields a reusable `IDynamicExpression` |
| `DynamicClassCreator` | Reflection.Emit | Emits dynamic classes/fields from column metadata as the typed host for the above |

Where this shows up: the `<script lang="js">` blocks inside mappers, Excel formula columns, and computed columns in data files (`DataSetColumnMeta` carries an `algrithOper` + `flushOut` pair, i.e. derived columns are evaluated at write time).

`ReversePolishNotationUtils` is a standalone RPN evaluator for arithmetic without a script engine — used for cheap derived values.

### IoC container

The framework does not build its own container; it layers "annotations + nested graph assembly" on top of Microsoft.Extensions.DependencyInjection.

```csharp
[Service(ServiceLifetime.Singleton)]
public class UserOperService : IUserOperService
{
    [Resource] private ISysUserRepository _userRepository;
    [Resource] private IBaseRepository<SysRole, long> _roleRepository;

    public UserOperService(IAccountService account) { /* ctor injection works too */ }
}
```

Implementation notes:

- `CustomIocExtensions.AddCustomIoc()` — scans `[Service]`, registers the first non-`System` interface as primary and forwards the rest, pre-compiling constructor delegates via `NestedBeanActivator.PreCompile`. It also honours `AppConfigurtaionServices` assembly filtering.
- `NestedBeanActivator` — recursively builds a nested dependency graph and fills `[AutoInject]` / `[Resource]` members, with circular-reference handling and ordered disposal.
- `RegServiceContext` — static facade: `ScanServices(typeof(ServiceAttribute))`, `Register`, `RegisterObject`, `GetBean<T>()`, `InjectMembers(instance)`, `IsRegistered`, `ScanAndReloadService`, `DoDispose` / `DoDisposeAsyn`; used where constructor injection isn't available (e.g. `DbContext`).
- `DependInjectionExtendsion.AddParameterInject<TInterface, TImpl>()` — Castle.Core dynamic proxy attaching `ParameterInjectionInterceptor` for method-parameter-level injection.
- `UniversalAutoWiredControllerActivator` — replaces `IControllerActivator` so controllers get field injection as well.

### Metadata and DDL generation

```csharp
// read metadata: columns / tables / comments / constraints, per dialect
List<ColumnMeta> cols   = DataMetaUtils.GetTableColumns(dao, conn, "t_test");
List<TableMeta>  tables = DataMetaUtils.GetTables(dao, conn);
Dictionary<string,string> comments = DataMetaUtils.GetComment(dao, conn, "t_test");
List<DbConstraint> cons = DataMetaUtils.GetConstraintBySql(dao, conn, "t_test");

// emit CREATE TABLE straight from entity annotations
ModelSqlGenerator.GenerateSql(Constants.DbType.Mysql, dialect, File.Create("d:/ddl.sql"));
```

`ColumnMeta` covers `ColumnName / ColumnType / DataType / PrimaryTag / IncrementTag / SequnceName / Nullable / Comment / Length / Scale / Percise`, which makes it a usable substrate for code generation, schema sync and lineage analysis. Combined with `verifyMeta: true`, mismatches between entities and tables surface at startup rather than in production.

### Logic delete and auto-fill

- `[LogicColumn(ValidValue = 1, InvalidValue = 0)]` plus `dao.SetLogicColumn()` / `SetValidValue()` / `SetInvalidValue()`: queries append the validity predicate automatically and `RemoveLogic` becomes an `UPDATE`.
- `IMetaObjectHandler` + `ColumnAutoFillHandler` (`Frameset.Web/Dao/Handler`): creator, create time, updater, update time filled before writes — the MyBatis-Plus MetaObjectHandler idea, on the framework's own interceptor contract.

### Security and licensing

`Frameset/Core/Security`:

- `LicenseUtils.ValidateLicense()` verifies a license file against the embedded `Frameset.Resources.public.pem` public key, checking signature and validity window; `GenerateDefaultLicense(privateProvider, stream, days)` issues licenses on the vendor side.
- `RsaUtils` (~400 lines) — key generation, PEM/OpenSSL import, chunked encrypt/decrypt, sign/verify.
- `CiperUtils` — common symmetric ciphers.
- `MachineUtils` — machine id, CPU serial, system serial, disk serial, real LAN IP and OS detection, which is what makes a license machine-bound.

## Documents and Data Lake

### Streaming Excel / Word engine

`Frameset/Office` is a **hand-written OOXML implementation** (`XMLStreamReader`, `XmlBufferWriter`, `OpcPackage`, `CellEnumerator`, `BodyElementEnumerator`) — no NPOI, no EPPlus, no OpenXML SDK, no Office installation.

Writing (millions of rows, flat memory):

```csharp
SheetPropBuilder builder = SheetPropBuilder.NewBuilder();
builder.AddCellProp("name", "name", Constants.MetaType.STRING, false)
       .AddCellProp("time", "time", Constants.MetaType.TIMESTAMP, false)
       .AddCellProp("value1", "dval", Constants.MetaType.DOUBLE, false)
       // formula column: {P} is substituted with the row number
       .AddCellProp(new ExcelCellProp("diff", "diff", Constants.MetaType.FORMULA, "(D{P}-E{P})/C{P}"));

ExcelSheetProp prop = builder.Build();
using SingleWorkBook wb = new(File.Create("d:/out.xlsx"), true, prop);
wb.MaxRows = 500000;              // rolls over into a new sheet automatically
wb.BeginWrite();

Dictionary<string, object> row = [];
for (int j = 0; j < 1_200_000; j++)
{
    row.Clear();
    row.TryAdd("name", "col" + j);
    row.TryAdd("time", DateTime.Now);
    row.TryAdd("dval", j * 1.5);
    wb.WriteRow(row);             // or wb.WriteEntity(obj)
}
```

Two ways to describe a sheet: annotations (`[ExcelSheet]`, `[ExcelColumn]`, `[ExcelColumnIndex]`, `[ExcelColumnName]`, `[ExcelFormula]`) or the dynamic `SheetPropBuilder` (which also exposes `StartRow`, `StartCol`, `SheetName`, `TemplateFile`).

Reading: `new WorkBook(stream, writeTag: false, prop)` then `GetMapEnumerator(sheet, prop)` yields one dictionary per row; or `new WorkBook(stream, false, typeof(T))` for typed reads. Word goes through `Document` / `BodyElementEnumerator`.

Database straight into Excel — one callback, no intermediate list:

```csharp
context.DoWithQuery("select * from t_batch_test", [], (reader) =>
{
    using var wb = new SingleWorkBook(new FileStream("d:/out.xlsx", FileMode.Create), true, reader);
    wb.BeginWrite();
    wb.WriteRecords(reader);
}, doRead: false);
```

Styling primitives: `Font`, `Fill`, `Border`, `Alignment`, `CellStyle`, `StyleHolder`, `DataValidation`, `Formula`, `CellAddress`, `CustomProperty`; date handling via `DateUtils` (Excel serial ↔ `DateTime`), shared strings via `ShardingStrings`, cell mapping via `MapSpiltter` and `CellProcessor`.

### Unified file system

`IFileSystem` erases the difference between local disks, remote servers and object storage — the readers above simply do not know where a file lives.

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

using Stream input = fs.GetInputStream("a/b.parquet");   // transparent decompression
using (var pair = fs.GetWriter("a/c.csv"))               // Tuple<Stream, StreamWriter>
{
    pair.Item2.WriteLine("id,name");
    fs.FinishWrite(pair.Item1, "a/c.csv");               // triggers multipart completion
}

bool exists  = fs.Exist("a/b.parquet");
bool isDir   = fs.IsDirectory("a/");
long size    = fs.GetStreamSize("a/b.parquet");
List<string> children = fs.List("a/");
fs.Delete("a/tmp");
```

The factory wires `LOCAL / FTP / SFTP / HDFS / MINIO / S3 / ALIYUN(OSS) / TENCENTCOS`; `QiniuFileSystem` ships as a ready implementation you can use directly, and `FileSystemType` reserves `SMB / BOS / OBS`.

HDFS is reachable through **both WebHDFS (HTTP)** and **libhdfs (native)**, switched by `dfs.useWebHdfs` (`HdfsClient` vs `LibHdfsClient`). On the object-storage side, `UploadPartSupportStream` plus per-vendor `OutputStream` implementations mean **large writes never need a local temp file**.

Connection keys are centralised in `ResourceConstants`: `ftp.host/userName/password/port`, `sftp.*`, `dfs.baseUrl/userName/token/authType/hostname/port/useWebHdfs`, `fs.reUseCurrent`, `fs.encoding`, `csv.splitter`, `csv.containHeader`, `intput.dateFormat`, `input.timestampFormat`, `output.dateFormat`, `output.timestampFormat`.

### Multi-format readers and writers

CSV, JSON (including JSON Lines), XML, XLSX, Avro, Parquet, ORC, Arrow, Protobuf — ARFF is reserved in the enum.

```csharp
// read: one dictionary stream, compressed files read without unpacking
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

// enumerable / async flavours
DataCollectionDefine define = builder.Build();
foreach (MyDto d in define.GetEnumerable<MyDto>()) { /* ... */ }   // ObjectEnumerable<T> : IEnumerable<T>
await foreach (MyDto d in iterator.ReadAsync(define.Path, filterSql: "id > 100")) { }

// write Parquet with an explicit schema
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

`Constants.MetaType` = `SHORT INTEGER LONG FLOAT DOUBLE DATE TIMESTAMP STRING BOOLEAN CHAR CLOB BLOB NUMERIC FORMULA`. `FORMULA` columns are evaluated by a script engine before being written, so the reader/writer pair has derived-column support built in.

On the Protobuf side, `DynamicMessage` / `DynamicSchema` / `MessageDefinition` plus `[ProtoNumber]` let you read and write protobuf **from dictionaries, without generating stub `.cs` files**.

### Compression and PDF

`StreamDecoder` / `StreamEncoder` pick the codec by suffix or explicit config: gzip, bzip2, xz, zstandard, snappy, lz4, LZMA, zip (SharpCompress, SharpZipLib, ZstdSharp, Snappier, K4os, LZMA-SDK). Parquet and Avro inline codecs reuse the same path.

`ITextPdfFormGenerator` (iText) fills PDF form fields for report and contract generation.

### Message queues

```csharp
// AbstractQueueProducer<T> / AbstractQueueConsumer<T> carry settings in DataCollectionDefine
DataCollectionBuilder b = DataCollectionBuilder.NewBuilder();
b.ResourceType("kafka")
 .AddConfig(ResourceConstants.KAFKABROKERURL, "localhost:9092")
 .AddConfig(ResourceConstants.KAFKACONSUMERGROUPID, "demo-group")
 .AddConfig(ResourceConstants.KAFKAQUEUENAME, "t_order");

using var producer = new KafkaProducer<Dictionary<string, object>>(b.Build());
producer.SendMessage("t_order", "key-1", payload);

using var consumer = new KafkaConsumer<Dictionary<string, object>>(b.Build());
consumer.PoolMessage(msg => Handle(msg));    // EnableAutoCommit=false: commit offsets yourself
```

For RabbitMQ the keys are `rabbitmq.host / port / user / passwd / exchange / routingKey / queueName`; RocketMQ keys (`rocketmq.endpoint / accesskey / sercretkey / topics / groupId / messagegroup`) are already defined in `ResourceConstants`. Serialization is selected via `kafka.serializer` and shares the framework's Protobuf / MessagePack channels.

### Big-data stores

`Frameset.Bigdata` funnels everything into `INoSqlRepository<V, P>` — the interface intentionally mirrors `IBaseRepository<V, P>` (`GetById` / `SaveEntity` / `UpdateEntity` / `RemoveEntity` / `QueryBySql` / `QueryModelsByField` / `QueryModelsPage`). The abstract base `NoSqlRepository<V, P>` reads connection config from `DataCollectionDefine` and asserts the entity derives from `BaseEntity`; each store only overrides the write paths and query implementation.

**That means business code moves between MySQL and MongoDB / Elasticsearch by swapping the repository constructor.**

```csharp
var repo = new MongoDbRepository<SysUser>(define);
repo.SaveEntity(user);
SysUser u = repo.GetById("65f...");
PageDTO<SysUser> page = repo.QueryModelsPage(new PageQuery(20, 1));
```

| Package | Class | Client | Notes |
|---------|-------|--------|-------|
| `MongoDb` | `MongoDbRepository<V>` | MongoDB.Driver 3.5 | `string` primary key, Bson mapping |
| `Es` | `ElasticRepository<V,P>` | Elastic.Clients.Elasticsearch 9.2 | document/index/search; `QueryBySql` takes native JSON DSL |
| `Cassandra` | `CassandraRepository<V,P>` | CassandraCSharpDriver 3.22 | prepared statements, batching |
| `CouchDb` | `CouchDbRepository<V>` | `IHttpClientFactory` | document CRUD + `_find` |
| `Hbase` | `HbaseRepository<V,P>` | REST | table/row operations |
| `Graph` | `HugeGraphRepository<V,P>` | Gremlin.Net + JanusGraph.Net | `CreateSchema()`, `ExecuteScript()`, `GetEdgeFromVertex()`, `GetRelations()`, `GetGraphTraversal()` |
| `Etcd` | `ServiceDiscovery` | dotnet-etcd | `NewBuilder().WithEndPoint().Build()`, `RegisterInstance(..., takeLeaderShip)`, `GetLeader`, `Watch` |

`Frameset/Core/Raft/EtcdServiceClient` goes further with **leader election, lease keep-alive and distributed KV**: `Campaign`, `LeaderElectionAsync`, `KeepAlive`, `PutValue`, `Watch`, `GetChildrens` — enough to build single-writer scheduled jobs without a separate coordinator.

`Dao/SqlGenUtils` translates relational semantics into these stores (including `_find` DSL differences).

### Data mining

Two backends in `Frameset.Dataming`:

- **ML.NET**: `AbstractModeler` → `DbscanModeler` (with an index-accelerated implementation and `DbscanModel`) and `KMeansModeler`. `DynamicDictionaryDataView` makes a `Dictionary<string,object>` stream act as an `IDataView`, so **Avro/Parquet rows from the data lake feed the training pipeline with zero conversion**.
- **Weka via IKVM**: `KNNModeler`, `LogisticRegressionModeler`, `LinearRegressionModeler`, `SimpleCartModeler`, `TimeSeriesModeler`, `DBSCANModeler`, `EMClusterModeler`.

Combined with the unified file system and the ARFF format slot, the flow "pull Parquet from S3 → convert in memory → train → write scores back" needs no intermediate database.

## Microservice Capabilities

### API gateway

Two independent gateway implementations, for two different trade-offs.

**1. `Frameset.Gateway` — ASP.NET Core middleware**

- `GatewayMiddleware` matches routes by `PathPattern` prefix, returns 502 when nothing matches, and passes `/health` straight through for probing.
- `GatewayConsulRouterResolver` resolves `consul://ServiceName` into a live instance address.
- Per-route `StripPrefix` (bool), `PrefixPath`, `AllowMethod`, `QueryParams` handling aligns with common Spring Cloud Gateway semantics.
- `ServiceRegisterController` and `GatewayRedirectController` expose registration/redirect management endpoints.

**2. `Frameset.NioGateway` — raw NIO, no Kestrel**

- `GatewayConnectionHandler : ConnectionHandler` owns the `ConnectionContext` and parses HTTP itself (~490 lines), which removes the host pipeline from the hot path.
- `NioServerHostedService` registers the listener as an `IHostedService` on `ServerPort`.
- `AbstractLoadBalancer` implements round-robin over a `Volatile.Read`-guarded endpoint list protected by a `SpinLock`, plus:
  - `ReportInstanceFailure(endpoint, duration)` → a *fusing* window during which the instance is skipped;
  - `EvictFailedEndpoint` / `AddNewEndpoint` for dynamic membership;
  - a deliberate degradation path: when every instance of a service is fused, the balancer logs a warning and forces a retry against the full list rather than returning an error.
- `ConsulLoadBalancer` and `NacosLoadBalancer` supply the instance list; `ConsulEventDrivenWatcher` pushes `ADD / MODIFY / DELETE` node changes instead of polling.

Route configuration lives in **Consul KV or Nacos config** (key `gateway-config` by default), loaded by `ConsulConfigurationProvider` / `NacosConfigurationProvider` + `GatewayConfigurationSource` and consumed through `IOptionsMonitor<GatewayConfig>` so edits take effect without a restart. The shape matches Spring Cloud Gateway:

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
    stripPrefix: true
    allowMethod: [GET, POST]
services:
  - name: order-service
    nodes:
      - { id: n1, address: 10.0.0.11, port: 8081 }
```

### Service registration and discovery

| Implementation | Mechanism |
|----------------|-----------|
| `ConsulRegisterWorker` | `IHostedService`: registers on start with a TTL check, de-registers on shutdown |
| `NacosRegisterWorker` | `INacosNamingService.InstanceRegister` + heartbeat |
| `ServiceDiscovery` (etcd) | `RegisterInstance(serverPath, serverName, electPath, masterPath, takeLeaderShip)` — registers and optionally claims leadership in one call |

`ConsulEventDrivenWatcher` + `NodeChangeEventArgs` push upstream membership into the gateway route cache, so failover is seconds rather than minutes.

### Distributed tracing

The most interesting part of the framework: **SQL is captured without touching business code and without adding an instrumentation SDK — by rewriting IL at runtime.**

- `DbOperationHacker.Initialize(httpContextAccessor)` uses **Harmony** to patch methods under the namespaces in `scanNamespaces`. `BeforeExecute` / `AfterExecuteReader` / `AfterExecuteNonQuery` attach SQL, parameters, elapsed time and exceptions to the current `Activity`.
- `ProbeAgentTransformer(enhancedNamespaces)` uses **Mono.Cecil** to rewrite target assembly IL — the ahead-of-time option. `ProbeDbTransformer` specialises the DAO layer.
- `Plugins/Datasource`: `ProxyDbConnection`, `ProxyDbCommand`, `ProxySqlDialect`, `CommonDbParameterCollection` — the decorator route, wrapping the real `DbCommand` so SQL emitted by third-party libraries is recorded too. `DbTracer` opens spans on `ActivitySource("Framset.Core.DbTracer")` named after the leading SQL keyword, as `ActivityKind.Client`.
- `GlobalTracer` exposes `StartTrace` / `EndTrace` / `FailedTrace` over `ActivitySource("Runtime.Sync.Tracer")`; failures are recorded as an `exception` `ActivityEvent` plus `exception.type`, `exception.message`, `exception.stacktrace` tags.
- Export goes through **OpenTelemetry**: Console, Zipkin and OTLP. `Frameset.WebMvc/Program.cs` shows the wiring, including ASP.NET Core and HttpClient auto-instrumentation:

```csharp
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("Frameset.WebMvc"))
    .WithTracing(t => t
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSource("Runtime.Sync.Tracer")        // serverless / dynamic functions
        .AddSource("Framset.Core.DbTracer"));     // DAO spans
// .AddZipkinExporter(o => o.Endpoint = new Uri("http://localhost:9411/api/v2/spans"))
// .AddOtlpExporter(o => o.Endpoint = new Uri("http://localhost:4317"))
```

`Program.cs` registers `"Dynamic.Database.Profiler"` as an additional source; add every `ActivitySource` name you want collected, otherwise the spans are created but not exported.

`ProxySqlDialect` closes the loop: `ProjectConfiguration` accepts a `Func<string, AbstractSqlDialect>` so a proxied dialect can be injected at composition time (`UsingConfiguration(yaml, proxyFunc)`).

### Serverless function hot-swapping

Add an endpoint without a controller and without a restart. Parameters such as `IBaseRepository` or `IAdoDao` are injected by the framework:

```csharp
public class TestService
{
    // declare only what you need: HttpRequest / HttpResponse / primitives / repositories
    [ServerlessFunc]
    public static object GetRole(HttpRequest request, HttpResponse response,
                                 long id, IBaseRepository<SysRole, long> repository)
    {
        return repository.GetById(id) ?? "NOT FOUND";
    }
}
```

```csharp
app.UseServerless();   // default prefix /serverless, override with "serverlessPrefix" in appsettings
app.UseMiddleware<SecurityBypassMiddleware>();
```

A request to `GET /serverless/GetRole?id=1` has its trailing path segment treated as the function name and handed to `DynamicFunctionLoader.InvokeFunctionDynamic(request, response, callFunc)`:

- **DLL hot-swapping** — `Stream.RegisterFunction(assemblyName)` loads the byte stream into a collectible `AssemblyLoadContext(name, isCollectible: true)`; `UnRegisterFunction(assemblyName)` unloads and releases it. `ServerlessController` already exposes these as `GET api/Serverless/Register?path=xxx` and `GET api/Serverless/Remove?path=xxx`, using the configured `IFileSystem` to fetch the binary. Upload a dll, get a new API; delete it, it's gone — no restart.
- **Source hot-compilation** — CS-Script / Roslyn compile C# text into delegates on the fly, which suits rules and report definitions that change often.
- **Registry** — `DynamicFunctionLoader` (~290 lines) scans `[ServerlessFunc]`, enforces `AllowMethods`, and runs `InitFunc` exactly once with `InitParameter` as its context.
- **Binding** — `ParameterInjectionInterceptor` plus `[ServerlessParameter]` map HTTP arguments to method parameters with type conversion.
- **Tracing** — executions report through `GlobalTracer`, so hot-swapped functions land on the same trace as the rest of the request.
- `SecurityBypassMiddleware` and `DeChunkerMiddleware` handle auth bypass rules and chunked bodies.

## Web Foundation

`Frameset.Web` is a turnkey enterprise-console base; `Frameset.WebMvc` is its complete reference implementation.

**Authentication and authorization**

- JWT Bearer via `AuthController` + `LoginServiceImpl.DoLogin(...)`: captcha check → `IPasswordEncoder` verification → `JwtSecurityToken` issue; session and permission sets live in Redis (`IConnectionMultiplexer` / `IDatabase`, keys such as `user:jwt:{sessionId}`), deleted on logout. `SwitchTenant(...)` re-signs the token when changing tenants, so no re-login is required.
- `JwtBearerEvents.OnMessageReceived` is extended to read the token from header, cookie or query string.
- `UserAuthenticationHandler` is a custom authentication handler; `LoginUser` (~100 lines) carries user, tenant, organisation, roles and permissions.
- `PermissionHandler` + `PermissionRequirement` turn `[PreAuthorization(Roles=..., Permissions=...)]` into `IAuthorizationRequirement`, registered with `AddAuthorizationBuilder().AddPolicy(...)` — see the `PERMISSION.SysUser` / `.SysOrg` / `.SysRole` policies in `Program.cs`.
- `LoginFilter`, and `RepeatSubmitFilter` + `[RepeatSubmit(AllowAccessNum = 3)]` + `RepeatedSubmitCache` for idempotency.
- `CaptchaController` backed by `builder.Services.AddCaptcha(...)`.
- `IPasswordEncoder` ships two implementations: `BCryptPasswordEncoder` and `Md5PasswordEncoder` (salted, for legacy compatibility).
- `IpUtils` (real client IP), `CookieUtils`, `SessionExtension`, `ISecurityUtils` / `SecurityUtils`.

**Fast CRUD**

```csharp
// three generics: bind your business service
public class SysUserController : AbstractController<ISysUserService, SysUser, long> { }

// two generics: table-only CRUD via IDbContext + entity reflection
public class RegionController : AbstractCrudController<Region, long> { }
```

The base classes provide `SaveEntity(object)`, `UpdateEntity(object)`, `GetEntity(P)`, `RemoveEntity(P)`, `RemoveEntities(string ids)`, `QueryPage<T>(PageQuery)`, `QueryModelPage<T>` and `QueryPageLinq<T>` as protected methods; subclasses usually add nothing but `[Route]` and the HTTP verb attributes. `AbstractCrudController` also resolves the default projection from `isDefaultColumnModel`.

Uniform responses come from `AbstractControllerBase.OutputMsg(object)` / `OutputErrMsg(string)`. `CustomJsonConvert` (~210 lines of `JsonConverter`) handles long-precision loss, date formatting and null-ignoring. `WebPageDto` / `PageDTO` are the pagination contract; `RouterDto` emits the menu route tree.

**Domain models included**

| Group | Models |
|-------|--------|
| User (`Model/User`, 11) | `SysUser` `SysRole` `SysUserRole` `SysUserOrg` `Employee` `Employer` `SysOrgEmployee` `UserApply` `UserRegister` `SystemNotice` `UserSystemNotice` |
| Organisation (`Model/Org`, 7) | `SysOrg` `Enterprise` `EnterpriseJourney` `TenantInfo` `TenantUser` `TenantUserInvite` `SysResponsibility` |
| System (`Model/System`, 6) | `SysResource` `SysResourceRole` `SysResourceUser` `SysCode` `SysCodeset` `Region` |
| Root (2) | `AbstractModel` `UserRefreshToken` |

Multi-tenancy, organisation hierarchy, RBAC resource permissions, dictionaries, regions and notifications are already modelled — business entities just extend `BaseEntity` / `AbstractModel`.

`ApplicationContext` gives request-scoped static access, `ServiceCollectionUtil` handles composition, and `DynamicFunction` supports the loader's function objects.

## Project Layout

```
dotnetframe/
├── dotnetframe.sln
├── LICENSE                         Apache-2.0
├── README.md / README.en.md
│
├── Frameset/                       → assembly Frameset.Core (Robin.Frameset.Core 1.3.4)
│   ├── Core/
│   │   ├── Annotation/             14 ORM / IoC / Serverless annotations
│   │   ├── Common/                 Constants (9 enum groups), ConvertUtil, CollectionUtil, ResourceConstants
│   │   ├── Configuration/          ProjectConfiguration: yaml load, datasource registration, appName/etcdHost
│   │   ├── Context/                AbstractDbContext, DbContext, LinqDbContext, DbContextFactory,
│   │   │                           UnitofWork, RegServiceContext, UpdateEntry, CrudUtils
│   │   ├── Dao/                    DAOFactory, AdoDao, IAdoDao, DaoUtils, DataMetaUtils, MetaObject
│   │   │   ├── Meta/               7 SqlDialect implementations + factory + helper
│   │   │   ├── Handler/            IMetaObjectHandler hooks
│   │   │   └── Utils/              FilterCondition, SqlUtils, EntityReflectUtils,
│   │   │                           JoinConditionBuilder, EnumerableDataReader, CreateScriptUtils
│   │   ├── Db/                     DbUtils: DbType → ADO provider mapping
│   │   ├── Exceptions/             17 semantic exceptions (Dao/Config/Context/Operation/Web…)
│   │   ├── Extensions/             DependInjectionExtendsion (Castle dynamic proxy)
│   │   ├── FileSystem/             DataCollectionBuilder / DataCollectionDefine / DataSetColumnMeta
│   │   ├── Hardware/               MachineUtils: machine id, serials, NIC/IP, OS
│   │   ├── Interceptor/            ParameterInjectionInterceptor
│   │   ├── Ioc/                    CustomIocExtensions, NestedBeanActivator
│   │   ├── Linq/                   SqlExpressionVisitor, CustomQueryable, QueryGroupWrapper
│   │   ├── Mapper/                 SqlMapperConfigure, MapperConfig, ResultMap,
│   │   │                           Segment/(Select|Insert|Update|Delete|Script|Include|Batch…),
│   │   │                           Handler/(SelectHandler, CompositeHandler)
│   │   ├── Model/                  BaseEntity (dirty tracking + sub-entities), BaseModel
│   │   ├── Query/                  PageQuery, PageDTO
│   │   ├── Raft/                   EtcdServiceClient: election / lease / watch / KV
│   │   ├── Reflect/                AnnotationUtils, ReflectionUtils
│   │   ├── Repo/                   IBaseRepository, BaseRepository, RepositoryBuilder,
│   │   │                           RepositoryHelper, ParameterHelper
│   │   ├── Scripts/                CS-Script / ClearScript V8 / Jint / Flee / DynamicClassCreator
│   │   ├── Security/               LicenseUtils, RsaUtils, CiperUtils
│   │   ├── Service/                IService, ServiceImpl
│   │   ├── Sql/                    SqlBuilder
│   │   └── Utils/                  BeanUtils, ClassUtils, StringUtils, XmlUtils, FileUtil,
│   │                                 ModelSqlGenerator, ReversePolishNotationUtils,
│   │                                 WeakLruDictionary, CommandExecutor, LogUtils, DateTimeUtils
│   ├── Office/                     Excel (WorkBook / WorkSheet / Cell / Row / MapEnumerator /
│   │                               SheetPropBuilder / ExcelSheetProp) + Word (Document,
│   │                               BodyElementEnumerator) + Meta (Font/Fill/Border/…)
│   │                               all streaming XML; million-row xlsx
│   └── Resources/                  configQuery.xml, contenttype.properties, *.pem
│
├── Frameset.Common/               → Robin.Frameset.Common 1.3.4
│   ├── Data/Api/                   DataFileImporter (GetDataReader / GetEnumerable / ReadAsyn),
│   │                               DataFileExporter (GetDataWriter), ObjectEnumerable
│   ├── Data/Reader/                AbstractDataIterator + CSV/JSON/XML/XLSX/Avro/Parquet/ORC/Arrow/Protobuf
│   ├── Data/Writer/                AbstractDataWriter + the same nine writers
│   ├── Data/Utils/                 AvroUtils, ParquetUtils, ArrowUtils, ProtobufUtils
│   ├── FileSystem/                 IFileSystem, AbstractFileSystem, FileSystemFactory,
│   │                               LocalFileSystem, FtpFileSystem, SftpFileSystem, HDFSFileSystem,
│   │                               StorageConstants, CloudStorage/(S3,MinIO,OSS,COS,Qiniu)+OutputStream,
│   │                               Utils/(HdfsClient, LibHdfsClient …)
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
│   │                               + User/(11)   → 26 model classes total
│   ├── Services/                   IPasswordEncoder + BCrypt / MD5
│   └── Utils/                      ApplicationContext, DynamicFunctionLoader, DynamicFunction,
│                                   LoginUser, RepeatedSubmitCache, IpUtils, CookieUtils,
│                                   CustomJsonConvert, ServiceCollectionUtil, SessionExtension
│
├── Frameset.WebMvc/               sample web app (Controllers / Services / Dto / Vo / QueryDto /
│                                   Filter / mapper / Views / config.yml / appsettings.json)
├── Frameset.Gateway/              middleware-style gateway
├── Frameset.NioGateway/           raw NIO gateway
├── Frameset.Tracing/              Hacker / Transformer / Plugins-Datasource / Tracer
├── Frameset.Serverless/           serverless example
├── Frameset.Dataming/             MLNet/(Cluster,Utils) + Weka/(Classifier,Cluster,Utils)
├── Frametest/                     MSTest unit tests
└── ConsoleTest/                   runnable demos
```

## Dependency Matrix

| Category | Components |
|----------|------------|
| Relational drivers | MySqlConnector 2.6.2, Microsoft.Data.SqlClient 6.1.1, Npgsql 7.0.10, Oracle.ManagedDataAccess.Core 23.26.0, Net.IBM.Data.Db2 9.0.0, ClickHouse.Client 7.10.0 |
| NoSQL / search / graph | MongoDB.Driver 3.5.2, CassandraCSharpDriver 3.22.0, Elastic.Clients.Elasticsearch 9.2.2, Gremlin.Net 3.8.0, JanusGraph.Net 1.1.0, StackExchange.Redis 2.10.1 |
| Data formats | Apache.Arrow 23.0.0, Apache.Avro 1.12.1 (+BZip2/Snappy/XZ/Zstandard), Parquet.Net 5.3.0, ApacheOrcDotNet 1.0.0, Google.Protobuf 3.33.2, protobuf-net 3.2.56, MessagePack 3.1.12, Newtonsoft.Json 13.0.4 |
| Compression | SharpCompress 0.49.1, SharpZipLib 1.4.2, ZstdSharp.Port 0.8.6, Snappier 1.3.1, K4os.Compression.LZ4.Streams 1.3.8, LZMA-SDK 22.1.1 |
| File / object storage | FluentFTP 53.0.2, SSH.NET 2026.0.0, AWSSDK.S3 4.0.x, Minio 5.0.2, Aliyun.OSS.SDK.NetCore 2.14.1, Tencent.QCloud.Cos.Sdk 5.4.49, Qiniu 8.7.0 |
| Messaging | Confluent.Kafka 2.12.0, RabbitMQ.Client 7.2.0, RocketMQ.Client 5.1.0 |
| Script engines | Microsoft.CodeAnalysis.CSharp.Scripting 4.10, CS-Script 4.8.16, Microsoft.ClearScript.V8 7.5, Jint 4.10.1, Flee 2.0.0 |
| IoC / AOP | Autofac 8.4.0, Castle.Core 5.2.1 |
| IL / runtime enhancement | Mono.Cecil 0.11.6, Lib.Harmony 2.4.2 |
| Service governance | Consul 1.8.0, nacos-sdk-csharp 1.3.10, dotnet-etcd 7.2.0 |
| Observability | OpenTelemetry 1.17.0 (Console / Zipkin / OTLP / AspNetCore / Http), Serilog 4.3.0 |
| Resilience | Polly.Core 8.6.6 |
| Security | BouncyCastle.Cryptography 2.7.0, BCrypt.Net-Next 4.0.3, Microsoft.IdentityModel.* 7.7.1, System.IdentityModel.Tokens.Jwt |
| Documents / PDF | itext 8/9 + itext.bouncy-castle-adapter + itext.font-asian |
| ML | Microsoft.ML 5.0.0, Microsoft.ML.DataView 5.0.0 (Weka runs through IKVM; the reference is kept commented in the csproj) |
| Misc | YamlDotNet 16.3.0, SqlParserCS 0.6.5, ExtendedNumerics.BigDecimal 3001.1, Lazy.Captcha.Core 2.2.4, Obfuscar 2.2.50 |

> Most `PackageReference` entries carry `PrivateAssets="All"`, meaning package references **do not flow transitively to consuming projects**. Consumers must declare the specific DB driver or storage SDK they actually use. This is intentional: it stops the framework from dragging tens of megabytes of unused clients into every application.

## Build and Run

Developed on Windows (several demo paths use `d:/` and `f:/`); the core libraries also compile on Linux.

```bash
git clone https://gitee.com/robinhoodjim/donetframe.git
cd donetframe

dotnet restore dotnetframe.sln
dotnet build dotnetframe.sln -c Release

# unit tests (MSTest)
dotnet test Frametest/Frametest.csproj

# run a full CRUD demo
#   1) edit host/port/user/password/catalog in ConsoleTest/config.yml
#   2) uncomment DoAdoTest(); in ConsoleTest/Program.cs
dotnet run --project ConsoleTest

# start the sample site (needs MySQL + Redis)
dotnet run --project Frameset.WebMvc

# start the gateway (needs Consul or Nacos; config lives at KV key gateway-config)
dotnet run --project Frameset.NioGateway
```

**Release builds automatically run Obfuscar obfuscation** (`Frameset/Obfuscar.xml` and `Frameset.Common/Obfuscar.xml` are invoked from a `PostBuild` target); the obfuscated output lands in `$(OutputPath)/Obfuscar/` and is copied back over the original dll. Debug under the Debug configuration, otherwise stack frames will be symbol-stripped.

**Suggested adoption order**: `Robin.Frameset.Core` → `Robin.Frameset.Common` (files / data lake) → `Robin.Frameset.Web` (web base) → `Robin.Frameset.Bigdata` (NoSQL).

## License

Apache License 2.0 — see [LICENSE](./LICENSE).

This is an independently developed personal project, evolving over a long period, and written by hand rather than assembled from AI output. Issues and pull requests are welcome.
