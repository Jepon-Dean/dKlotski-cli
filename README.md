# HuarongSolver

一个使用 C# / .NET 8 编写的华容道最短路径求解器。

程序接收棋盘尺寸、所有矩形方块的初始位置与大小，以及指定方块的目标位置，然后使用 A* 算法计算最少移动步数，并输出完整移动路径。

## 移动规则

- 棋盘和方块均使用整数格子。
- 所有方块都是轴对齐矩形，不允许旋转。
- 坐标从 `0` 开始，`(0, 0)` 位于棋盘左上角。
- 方块位置表示该方块的左上角坐标。
- 每次只能选择一个方块，向左、右、上、下移动一格。
- 移动后方块不能超出棋盘，也不能与其他方块重叠。
- 一个方块连续移动多格时，每移动一格计一步。
- 当指定方块的左上角到达目标坐标时，求解完成。

## 环境要求

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## 构建

在项目根目录执行：

```bash
dotnet build "dKlotski-cli.slnx"
```

## 输入格式

程序从标准输入读取空白分隔的整数：

```text
boardWidth boardHeight
blockCount
id posX posY width height
...共 blockCount 个方块...
targetBlockId targetX targetY
```

字段含义：

| 字段 | 含义 |
|---|---|
| `boardWidth` | 棋盘宽度 |
| `boardHeight` | 棋盘高度 |
| `blockCount` | 方块数量 |
| `id` | 方块唯一 ID，可以不连续 |
| `posX`、`posY` | 方块左上角的初始坐标 |
| `width`、`height` | 方块占用的宽度和高度 |
| `targetBlockId` | 需要移动到目标位置的方块 ID |
| `targetX`、`targetY` | 目标方块左上角的目标坐标 |

换行只用于提高可读性，空格、制表符和换行在解析时效果相同。

输入必须满足：

- 棋盘宽度和高度大于 `0`。
- 至少有一个方块。
- 方块宽度和高度大于 `0`。
- 每个方块 ID 唯一。
- 初始方块不能越界或互相重叠。
- 目标坐标必须能够完整容纳目标方块。

## 使用方法

### 使用输入文件

创建 `puzzle.txt`：

```text
3 2
1
42 0 0 1 1
42 2 1
```

这个棋局表示：

- 棋盘大小为 `3 × 2`。
- 只有一个 `1 × 1` 方块，ID 为 `42`。
- 方块初始位置为 `(0, 0)`。
- 目标左上角位置为 `(2, 1)`。

在 Bash 中运行：

```bash
dotnet run --project "dKlotski-cli.csproj" < puzzle.txt
```

在 PowerShell 中运行：

```powershell
Get-Content puzzle.txt | dotnet run --project "dKlotski-cli.csproj"
```

输出示例：

```text
SOLVED 3
42 0 0 1 0
42 1 0 2 0
42 2 0 2 1
```

第一行表示最短路径需要 `3` 步。之后每行表示一次移动：

```text
blockId fromX fromY toX toY
```

例如：

```text
42 0 0 1 0
```

表示将 ID 为 `42` 的方块从左上角坐标 `(0, 0)` 移动到 `(1, 0)`。

## 输出与退出码

### 找到最短路径

```text
SOLVED stepCount
blockId fromX fromY toX toY
...
```

退出码为 `0`。

如果目标方块初始时已经位于目标坐标，则输出：

```text
SOLVED 0
```

### 棋局无解

```text
UNSOLVABLE
```

退出码为 `1`。

### 输入错误

错误信息写入标准错误流：

```text
ERROR: 错误原因
```

退出码为 `2`。常见错误包括缺少字段、字段不是整数、方块 ID 重复、方块越界、初始方块重叠、目标方块不存在或目标位置不合法。

## 算法原理

### 1. 状态表示

一个搜索状态只记录所有方块当前的左上角位置。方块的 ID、宽度和高度在搜索过程中不会改变，由 `Board` 和 `BlockInfo` 保存。

二维坐标被转换为一维位置：

```text
position = y × boardWidth + x
```

方块按照输入顺序获得稳定的内部下标。外部方块 ID 只用于查询和输出，因此 ID 不需要从 `0` 开始，也不需要连续。

### 2. 位棋盘

生成移动时，程序使用 `BitBoard` 标记当前被占用的格子。每一个 `ulong` 可以记录 64 个格子的占用状态，因此棋盘不受单个 64 位整数的大小限制。

对于一个矩形方块，不需要重新检查移动后的全部区域，只需检查移动方向上新进入的边缘：

- 向左：检查新进入的最左列。
- 向右：检查新进入的最右列。
- 向上：检查新进入的最上行。
- 向下：检查新进入的最下行。

如果新进入的所有格子均为空，并且方块不会越界，就生成一个后继状态。

### 3. Zobrist 哈希

每个状态使用 Zobrist 哈希加速字典查询。哈希值由每个“方块内部下标 + 当前一维位置”对应的确定性随机值异或得到：

```text
hash(state) = key(0, position0)
            XOR key(1, position1)
            XOR ...
```

移动一个方块时，只需移除旧位置的键并加入新位置的键，无需重新计算整个状态：

```text
newHash = oldHash XOR oldPositionKey XOR newPositionKey
```

Zobrist 哈希只用于提高查找效率，不作为状态相等的唯一依据。`State.Equals` 还会比较所有方块的位置，因此哈希碰撞不会把两个不同状态误判为同一个状态。

### 4. A* 搜索

每个合法的一格移动都是搜索图中的一条边，边权固定为 `1`。A* 按以下代价选择优先扩展的状态：

```text
f(state) = g(state) + h(state)
```

其中：

- `g(state)`：从初始状态到当前状态已经移动的步数。
- `h(state)`：目标方块当前位置到目标坐标的曼哈顿距离。

启发函数为：

```text
h = |currentX - targetX| + |currentY - targetY|
```

每一步最多只能让目标方块在横向或纵向接近目标一格，移动其他方块不会直接减少这段距离。因此曼哈顿距离不会高估剩余最少步数，是可采纳启发函数。A* 在取出目标状态时得到的路径就是最短路径。

程序使用 `gScore` 保存每个状态当前已知的最小步数，避免重复搜索代价更高的相同状态；同时保存父状态和对应移动，在找到目标后反向重建完整路径。

### 5. 无解判定

如果优先队列为空，说明从初始状态能够到达的所有合法状态都已搜索，仍没有任何状态让目标方块到达指定坐标，此时返回 `UNSOLVABLE`。

## 模块技术文档

程序按照“静态棋局定义、动态搜索状态、移动生成、最短路搜索、输入输出”分层。各模块的技术说明如下。

### `BlockInfo.cs`：方块静态信息

#### 核心类型

```csharp
internal sealed class BlockInfo
```

#### 职责

保存一个方块在整个搜索过程中不会变化的信息：

- `Id`：外部方块标识。
- `Width`：方块宽度。
- `Height`：方块高度。
- `Area`：方块占用面积，等于 `Width × Height`。

#### 构造规则

```csharp
new BlockInfo(id, width, height)
```

`width` 和 `height` 必须大于 `0`，否则抛出 `ArgumentOutOfRangeException`。`Id` 可以是任意 `int`，但同一棋盘中的唯一性由 `Board` 检查。

#### 设计说明

方块坐标不保存在 `BlockInfo` 中，因为位置会随着搜索不断变化。静态尺寸与动态位置分离后，所有状态可以共享同一组 `BlockInfo`，避免在每个状态中重复存储 ID 和尺寸。

---

### `Board.cs`：棋盘定义与初始状态验证

#### 核心类型

```csharp
internal sealed class Board
```

#### 职责

`Board` 保存一个求解任务中不变的棋盘信息：

- `Width`、`Height`：棋盘尺寸。
- `CellCount`：总格子数。
- `BlockCount`：方块数量。
- `_blocks`：按照输入顺序保存的方块静态信息。
- `_initialPositions`：每个方块的初始一维位置。
- `_indexById`：外部方块 ID 到内部数组下标的映射。

#### 构造接口

```csharp
new Board(
    int width,
    int height,
    IEnumerable<BlockInfo> blocks,
    IEnumerable<(int X, int Y)> initialTopLefts)
```

构造函数负责完成以下验证：

1. 棋盘宽度和高度必须大于 `0`。
2. 方块列表不能为空。
3. 方块数量必须与初始位置数量一致。
4. 每个方块 ID 必须唯一。
5. 每个方块必须能够完整放入棋盘。
6. 初始状态中的任意两个方块不能重叠。
7. `width × height` 不能发生整数溢出。

#### 坐标系统

二维坐标与一维位置之间的转换为：

```text
position = y × Width + x
x = position mod Width
y = position / Width
```

相关方法：

```csharp
int ToPosition(int x, int y)
(int X, int Y) ToCoordinates(int position)
bool IsCellInside(int x, int y)
bool Fits(BlockInfo block, int topLeftX, int topLeftY)
```

`Fits` 判断一个矩形方块以指定坐标作为左上角时能否完整位于棋盘内。它不判断与其他方块是否重叠。

#### ID 与内部下标

```csharp
bool TryGetBlockIndex(int blockId, out int blockIndex)
```

外部 ID 可以不连续；搜索状态使用紧凑的内部下标访问位置数组。修改代码时不能把方块 ID 直接当作数组下标。

---

### `BitBoard.cs`：棋盘占用位图

#### 核心类型

```csharp
internal sealed class BitBoard
```

#### 职责

使用位运算记录棋盘中哪些格子已被占用。内部使用 `ulong[]`，每个 `ulong` 保存 64 个格子的状态。

#### 核心接口

```csharp
void Set(int cellIndex)
bool IsSet(int cellIndex)
bool IsClear(int cellIndex)
void Clear()
```

格子 `cellIndex` 所在的数组元素和位偏移为：

```text
wordIndex = cellIndex >> 6
bitIndex  = cellIndex & 63
```

设置格子时执行：

```text
words[wordIndex] |= 1UL << bitIndex
```

#### 使用位置

- `Board` 在构造时使用位图检查初始方块是否重叠。
- `MoveGenerator` 为每个展开状态建立占用位图，并检查方块移动方向上的新边缘。

`BitBoard` 是可变的临时工具，不属于 `State` 的持久数据。这样可以避免每个搜索状态同时保存位置数组和重复的占用信息。

---

### `ZobristHash.cs`：状态增量哈希

#### 核心类型

```csharp
internal sealed class ZobristHash
```

#### 职责

为方块位置数组生成确定性的 64 位哈希，并在单个方块移动后以常数时间更新哈希。

#### 核心接口

```csharp
ulong Compute(ReadOnlySpan<int> positions)
ulong Update(
    ulong currentHash,
    int blockIndex,
    int oldPosition,
    int newPosition)
```

完整哈希由每个方块位置键异或得到：

```text
hash = key(0, position0) XOR key(1, position1) XOR ...
```

单个方块移动时：

```text
newHash = currentHash
          XOR key(blockIndex, oldPosition)
          XOR key(blockIndex, newPosition)
```

`Key` 使用固定种子和 SplitMix64 风格的混合过程动态生成，因此不需要分配“方块数 × 棋盘格数”的随机表，并且相同状态在不同运行中得到相同哈希。

#### 正确性约束

Zobrist 哈希可能发生碰撞，因此只能用于加速哈希表查找。两个 `State` 是否相等最终仍由完整位置数组决定，不能只比较 `Hash64`。

---

### `State.cs`：不可变搜索状态

#### 核心类型

```csharp
internal sealed class State : IEquatable<State>
```

#### 保存的数据

- `_positions`：按 `Board` 内部方块顺序保存的左上角一维位置。
- `Hash64`：当前位置数组对应的 Zobrist 哈希。
- `BlockCount`：状态中的方块数量。

状态不保存棋盘尺寸、方块宽高或 ID，这些静态信息统一从 `Board` 获取。

#### 创建初始状态

```csharp
State.CreateInitial(Board board, ZobristHash hasher)
```

该方法复制 `Board` 中的初始位置，避免搜索状态与棋盘内部数组互相修改。

#### 生成子状态

```csharp
State Move(int blockIndex, int newPosition, ZobristHash hasher)
```

移动时执行以下操作：

1. 克隆当前 `_positions` 数组。
2. 修改指定方块的位置。
3. 使用 `ZobristHash.Update` 增量更新哈希。
4. 返回新的 `State`，原状态保持不变。

#### 相等性

`State` 被用作 `Dictionary<State, ...>` 的键。相等判断依次检查：

1. 是否为同一对象。
2. 哈希和方块数量是否相同。
3. 完整位置数组是否逐项相同。

这种设计既利用哈希快速排除不同状态，也保证哈希碰撞不影响求解正确性。

---

### `SolverResult.cs`：移动与求解结果

#### `Move`

```csharp
internal readonly record struct Move(
    int BlockId,
    int FromX,
    int FromY,
    int ToX,
    int ToY)
```

记录一次完整移动，使用外部方块 ID 和移动前后的左上角坐标。合法 `Move` 的前后坐标曼哈顿距离始终为 `1`。

#### `SolverStatus`

```csharp
internal enum SolverStatus
{
    Solved,
    Unsolvable
}
```

区分成功找到路径和合法棋局无解。输入错误不属于求解状态，由 `Board`、`AStarSolver` 或 `Program` 通过异常报告。

#### `SolverResult`

```csharp
internal sealed class SolverResult
```

主要属性：

- `Status`：求解状态。
- `IsSolved`：是否找到路径。
- `StepCount`：成功时等于 `Moves.Count`，无解时为 `null`。
- `Moves`：从初始状态到目标状态的只读移动序列。

工厂方法：

```csharp
SolverResult.Solved(IEnumerable<Move> moves)
SolverResult.Unsolvable()
```

初始状态已经满足目标时，返回空移动序列，对应 `StepCount == 0`。

---

### `MoveGenerator.cs`：合法后继状态生成

#### 核心类型

```csharp
internal sealed class MoveGenerator
internal readonly record struct Successor(State State, Move Move)
```

`Successor` 将新状态和产生该状态的移动绑定在一起，供 A* 保存父链接。

#### 核心接口

```csharp
IEnumerable<Successor> Generate(State state)
```

#### 生成流程

1. 根据当前状态中所有方块的位置构建 `BitBoard`。
2. 按方块输入顺序遍历所有方块。
3. 按左、右、上、下的固定顺序尝试移动。
4. 检查移动后新进入的边缘是否越界或被占用。
5. 调用 `State.Move` 创建不可变子状态。
6. 返回子状态及对应的 `Move`。

对于宽为 `w`、高为 `h`、左上角为 `(x, y)` 的方块：

- 向左检查 `x - 1` 列，共 `h` 个格子。
- 向右检查 `x + w` 列，共 `h` 个格子。
- 向上检查 `y - 1` 行，共 `w` 个格子。
- 向下检查 `y + h` 行，共 `w` 个格子。

只检查新边缘是安全的，因为方块移动前后的重叠区域本来就由该方块自己占用。

#### 生成规则

- 不生成斜向移动。
- 不生成旋转。
- 不把连续滑动多格合并为一步。
- 不修改传入的父状态。
- 固定遍历顺序使同代价路径的选择具有可重复性。

---

### `AStarSolver.cs`：最短路径搜索

#### 核心类型与入口

```csharp
internal sealed class AStarSolver

SolverResult Solve(
    Board board,
    int selectedBlockId,
    int targetX,
    int targetY)
```

#### 调用前验证

`Solve` 首先完成以下检查：

1. 根据外部 ID 找到目标方块内部下标。
2. 验证目标左上角能够完整容纳目标方块。
3. 将目标坐标转换为一维位置。
4. 如果初始状态已经到达目标，立即返回 0 步结果。

目标位置当前被其他方块占用并不是输入错误，搜索可以通过移动其他方块清理目标区域。

#### 搜索数据结构

```csharp
PriorityQueue<QueueEntry, (int F, int H, long Sequence)> open;
Dictionary<State, int> gScore;
Dictionary<State, ParentLink> parents;
```

- `open`：按照 `f`、`h`、入队顺序选择下一个状态。
- `gScore`：记录每个状态当前已知的最小实际代价。
- `parents`：记录到达某状态的前一状态和移动，用于路径重建。
- `Sequence`：在 `f` 和 `h` 都相同时保持稳定、可重复的出队顺序。

#### 启发函数

```text
h(state) = |selectedX - targetX| + |selectedY - targetY|
```

因为一步只能将一个方块移动一格，所以目标方块至少需要移动其曼哈顿距离对应的步数。该启发函数不会高估实际剩余代价，因此 A* 保证返回最短路径。

#### 主循环

1. 从优先队列取出 `f` 最小的状态。
2. 如果队列项保存的 `G` 不等于 `gScore` 中的最新值，说明它已经过期，直接跳过。
3. 如果目标方块到达目标位置，反向读取 `parents` 并重建路径。
4. 使用 `MoveGenerator` 枚举所有合法后继。
5. 计算 `tentativeG = currentG + 1`。
6. 只在首次发现状态或找到更短路径时更新 `gScore`、父链接并重新入队。
7. 队列耗尽时返回 `Unsolvable`。

目标检查发生在状态出队时，而不是首次生成时，从而遵循 A* 的最优性条件。

---

### `Program.cs`：CLI 输入输出边界

#### 核心职责

- 从标准输入一次性读取全部文本。
- 使用 `TokenReader` 按顺序解析空白分隔整数。
- 构造 `BlockInfo[]`、初始坐标数组和 `Board`。
- 调用 `AStarSolver.Solve`。
- 按稳定的文本协议输出结果和退出码。

#### `TokenReader`

`TokenReader` 是 `Program` 的私有嵌套类型，提供：

```csharp
int ReadInt(string fieldName)
void EnsureEnd()
```

`ReadInt` 会区分缺失字段和非法整数，并在错误信息中包含字段名。`EnsureEnd` 保证目标坐标之后没有未解析的额外输入。

整数使用 `InvariantCulture` 解析，因此输入格式不受操作系统区域设置影响。

#### 异常边界

`Program` 捕获以下预期输入异常：

- `FormatException`
- `ArgumentException` 及其派生类型
- `OverflowException`

这些异常被转换为标准错误输出和退出码 `2`。合法但无法到达目标的棋局不会抛出异常，而是输出 `UNSOLVABLE` 并返回退出码 `1`。

---

### 模块调用关系

```text
Program
  ├─ 创建 BlockInfo
  ├─ 创建 Board
  │    └─ 使用 BitBoard 验证初始重叠
  └─ 调用 AStarSolver
       ├─ 创建 ZobristHash
       ├─ 创建初始 State
       ├─ 调用 MoveGenerator
       │    ├─ 使用 Board 获取尺寸和坐标
       │    ├─ 使用 BitBoard 构建当前占用
       │    └─ 使用 State.Move 创建后继状态
       └─ 返回 SolverResult
            └─ 包含 Move 路径
```

静态信息始终由 `Board` 提供，动态位置始终由 `State` 提供。移动合法性只由 `MoveGenerator` 负责，搜索顺序和最短路径只由 `AStarSolver` 负责，输入输出只由 `Program` 负责。

## 复杂度

设从初始棋局可到达的状态数为 `V`，合法状态转移数为 `E`：

- A* 的最坏时间复杂度取决于实际展开的状态和转移，使用优先队列时可表示为约 `O((V + E) log V)`。
- `gScore`、父链接和优先队列的空间复杂度为 `O(V)`。

华容道的状态空间会随棋盘大小和方块数量快速增长。曼哈顿距离保证最优性，但没有估计清理阻挡方块所需的额外代价，因此复杂棋局仍可能展开大量状态。
