# Uue

UI Toolkit のカスタム要素で画面部品を書くための小さな枠組みです。コンポーネントは `UueElement` を継承し、見た目は UXML、振る舞いは C# に分けます。

再利用する部品は **UXML-first** です。部品の UXML はルート要素をその部品の型にし、中に子を書きます。UI Builder ではその UXML をテンプレートとして置きます。Unity 標準の Template Instance なので、UI Builder で部品の中へ入って編集し、親へ戻れます。

## インストール

Unity Package Manager の Git URL で導入します。パッケージ名は `com.design-ambience.uue` です。

```json
{
  "dependencies": {
    "com.design-ambience.uue": "https://github.com/aoi/Uue.git"
  }
}
```

バージョンを固定する場合はタグを付けます（例: `#v0.1.0`）。

## 方針

- 部品の単位は、同じ名前の C# 型・UXML・USS の組です。1つのフォルダーにまとめます。
- 再利用する部品は、UI Builder の Library > Project > UI Documents (UXML) か Project ウィンドウから UXML を置きます。配置先には Template Instance（`TemplateContainer`）が1段入ります。
- 画面に1つしかないパネルは、親 UXML に型タグを置き、子をその場に書いてよいです。
- 子はコンストラクターの後に入ります。子に触る処理は `OnAttach` に書きます。
- コードから作る部品は `template.Instantiate<T>()` で作ります。UXML は、作る側の部品が `[UxmlAttribute] VisualTreeAsset` で受け取ります。`Resources` は使いません。
- UXML 同士の参照は GUID なので、Unity のビルドが依存関係をたどって必要な UXML だけを含めます。
- ゲームロジックは Play Mode のランタイムパネルでのみ動かします。UI Builder と Edit Mode のプレビューでは `OnAttach` を呼びません。
- 実行時の画面は Panel Renderer が UXML をパネルへ載せます。部品の処理は `OnAttach` / `OnDetach` に書き、MonoBehaviour の `OnEnable` でルートから子を探しません。
- ゲーム側へ自分を渡す部品は、`OnAttach` で登録し、`OnDetach` で外します。

## 構成

| パス | 役割 |
| --- | --- |
| `package.json` | UPM パッケージ定義 |
| `UueElement.cs` | 基底クラス。`Ref` / `On`、アタッチ寿命、付いているパネル |
| `UueTemplateExtensions.cs` | コードから部品を作る `Instantiate<T>` |
| `Editor/` | BEM class の確認と部品ひな型の作成 |
| `Samples/` | UueSample シーンとサンプル部品 |
| `Tests/Editor/` | Edit Mode の単体テスト |

アセンブリは `Uue`（本体）、`Uue.Editor`、`Uue.Samples`、`Uue.Tests` です。本体はゲーム固有コードと Editor API に依存しません。

## コンポーネントの書き方

```csharp
[UxmlElement]
public partial class CounterView : UueElement
{
    Label CountLabel => Ref<Label>();
    Button IncrementButton => Ref<Button>();

    protected override void OnAttach()
    {
        On<ClickEvent>(IncrementButton, _ => { /* ... */ });
    }
}
```

- `[UxmlElement]` と `partial` が必要です。入れ子型にはできません。
- 名前付き子孫は `Ref<T>()` で取ります。プロパティ名 `CountLabel` は要素名 `count-label` に変換されます。先頭が小文字の名前はそのまま使います。`HUDPanel` は `hud-panel` です。
- `Ref` の結果はデタッチまでキャッシュします。見つからない場合はエラーを1回出し、`null` を返します。
- イベントは `OnAttach` で `On<TEvent>(element, handler)` に登録します。デタッチ時に自動で外れます。
- イベント以外の後始末（C# イベントの解除、`LocalizedText` の破棄、スケジューラーの停止など）は `OnDetach` に書きます。
- デタッチ中の `On` はエラーになります。
- 1つの部品の `OnAttach` / `OnDetach` / `On` の解除が例外を出しても、他の部品の処理は続けます。
- ゲーム側のオブジェクトへ自分を渡すときは、`OnAttach` で登録し、`OnDetach` で外します。相手は受け取ったインスタンスを保持します。

### Panel Renderer

Panel Renderer は UXML をパネルへ載せる役です。ルートは `Awake` / `OnEnable` / `Start` では使えず、公式の受け取り口は reload callback です。Uue ではそのルートを覚えて子を探す必要はありません。ツリーがパネルに付くと各部品の `OnAttach` が走ります。

無効化するとツリーは残りますが、パネルからは外れるので `OnDetach` が走ります。再構築では `OnDetach` のあと、新しいツリーで `OnAttach` が再度走ります。

ポインタが UI の上か、フォーカスを外す、入力欄にフォーカスがあるか、といったパネル全体の判定は、`UueElement.AttachedPanels` を見ます。いま付いている Uue 部品がある Player パネルが入ります。

### 寿命

| タイミング | 動作 |
| --- | --- |
| コンストラクター | 要素だけができる。子と `[UxmlAttribute]` はまだ無い |
| UXML の適用 | `[UxmlAttribute]` が入り、子が足される |
| `AttachToPanelEvent` | Play Mode かつ Player パネルなら `OnAttach` |
| `DetachFromPanelEvent` | `OnDetach` のあと `On` で付けたコールバックを外し、`Ref` キャッシュ破棄 |

`RemoveFromHierarchy`、親の `Clear`、Panel Renderer の無効化や再構築でデタッチします。付け直すと `OnAttach` が再度走ります。Panel Renderer は無効化してもツリーを残しますが、パネルからは外れるので `OnDetach` が走ります。

## 再利用する部品（UXML-first）

1. 部品のフォルダーを作り、同じ名前で C# 型・UXML・USS を置く。Project ウィンドウで **Assets > Create > Uue Component** を使うと、この3点セットを作れる。
2. C# 型に `[UxmlElement]` を付ける。
3. UXML のルート要素をその型にし、冒頭の `<Style>` で同じフォルダーの USS を読む。class や inline style もルートに書ける。
4. 画面へは UI Builder でその UXML を置く。

ひな型の namespace は、作成先フォルダーかその親にある既存スクリプトから取る。見つからなければ namespace なしで作る。

```
Samples/TodoItem/
├─ TodoItem.cs     // [UxmlElement] partial class TodoItem : UueElement
├─ TodoItem.uxml   // <Style src="TodoItem.uss" /> + <Uue.Samples.TodoItem> root
└─ TodoItem.uss    // @import common, then rules for this component
```

- 1つの C# ファイルには1つの部品だけを書きます。部品専用のデータ型は同じファイルに置いてよいです（`LeaderboardView.cs` の `PlayerStanding`）。
- 部品の専用 class は BEM にします。ブロック名は型名を `ToElementName` と同じ規則で変換します。`TodoItem` は `todo-item`、要素は `todo-item__text`、修飾は `todo-item--selected` です。
- 複数の部品が使う見た目（カード、行、ボタンなど）は共通 USS に置き、部品の USS の先頭で `@import url("../UueSampleCommon.uss");` します。共通 class（`uue-card`、`uue-button` など）はそのまま使います。部品を単体で置いても見た目が揃います。
- 同じフォルダーに同じ名前の C#・UXML・USS がある部品は、Editor が専用 class を確認します。BEM でも共有 class でも `unity-` でもない名前は警告します。ソースは書き換えません。
- USS と UXML の補完は、別配布の Uue 拡張です。リポジトリは https://github.com/aoi/UueVSCode です。class 候補の右側に `Block` / `Element` / `Modifier` / `Element modifier` / `Shared` を出します。部品の USS では `.` を打つと候補が開き、BEM でも共有 class でも `unity-` でもない名前に警告を出します。共通 USS ではこの即時候補と警告は出しません。VS Code 向けに公開する想定で、Cursor ではローカルの VSIX から入れます。
- 画面に1つしかないパネルは、画面の USS（`UueSample.uss`）に書きます。
- `<Style>` は UXML の冒頭に置きます。テンプレートとして置くと `TemplateContainer` に付いて中の部品に効き、`Instantiate<T>` で作ると部品本体へ移ります。どちらでも同じルールが当たります。

LeaderboardView.uxml:

```xml
<ui:UXML xmlns:ui="UnityEngine.UIElements" editor-extension-mode="False">
    <Style src="LeaderboardView.uss" />
    <Uue.Samples.LeaderboardView class="uue-card" player-row-template="project://database/...PlayerRow.uxml...">
        <ui:Label text="LeaderboardView (ListView + data binding)" class="uue-card-title" />
        <!-- buttons, ListView, ... -->
    </Uue.Samples.LeaderboardView>
</ui:UXML>
```

親 UXML での配置:

```xml
<ui:Template name="LeaderboardView" src="project://database/Samples/LeaderboardView/LeaderboardView.uxml?..." />
<ui:Instance template="LeaderboardView" name="leaderboard" />
```

- 配置先で付けた `name`、class、inline style は外側の `TemplateContainer` に付きます。部品本体の属性を配置先で変えるときは、UI Builder の属性オーバーライドを使います。
- 部品本体の見た目は、部品 UXML のルートに書きます。

## コードから作る部品

`new T()` では子が入りません。部品 UXML を `Instantiate<T>` で複製します。

```csharp
[UxmlAttribute]
public VisualTreeAsset TodoItemTemplate { get; set; }

void AddItem(string text) =>
    TodoItems.Add(TodoItemTemplate.Instantiate<TodoItem>(p => p.Text = text));
```

- `Instantiate<T>` は UXML のルート要素 `T` を返します。`TemplateContainer` は挟みません。UXML 冒頭の `<Style>` は戻り値へ移します。
- ルートが1つで型が `T` でない UXML は `ArgumentException` です。
- `props` はツリーへ足す前に入るので、`OnAttach` から見えます。
- テンプレートは作る側の部品の `[UxmlAttribute] VisualTreeAsset` に、UI Builder の Inspector で設定します。部品 UXML のルートに書けば、その部品をどこに置いても付いてきます（`LeaderboardView` の `player-row-template`）。親に1つだけのパネルなら、配置先の型タグに書きます（`TodoListView` の `todo-item-template`、ゲームの `LobbyPanel` の `character-card-template`）。
- テンプレートが未設定のときはエラーを出し、部品を作りません。

## 画面パネル

画面に1つしかないパネルは、親 UXML がその場の子を持ちます。

```xml
<Uue.Samples.CounterView name="counter" class="uue-card">
    <ui:Label name="count-label" text="0" class="uue-count" />
    <ui:Button name="increment-button" text="+" class="uue-button" />
</Uue.Samples.CounterView>
```

UueSample では `SampleScreen` / `CounterView` / `TodoListView` がこの形です。ゲームの `CoinBlastGame.uxml` も、`GameHud` や `LobbyPanel` の子を親側に書いています。

## ListView

行は `makeItem` で `Instantiate<T>` します。`makeItem` は `ListView` が子として存在する `OnAttach` で設定します。

```csharp
players.makeItem = () => PlayerRowTemplate.Instantiate<PlayerRow>();
```

行の見た目とバインディングは行の UXML に置きます。`binding-source-selection-mode="AutoAssign"` なら、`makeItem` だけでも各行の `dataSource` が項目に割り当たります。ListView は行を再利用するので、クリック時の対象は `OnAttach` で覚えず、その時点の dataSource から取ります。

ListView の `item-template` でも行は作れますが、行ごとに `TemplateContainer` が入ります。ゲームの ListView 行（`ArenaRow` など）はこの形です。

## サンプル

`Samples/UueSample.unity` を開いて Play します。シーンの画面は Panel Renderer が載せます。

画面（`UueSample.uxml` / `.uss`）、画面パネル（`SampleComponents.cs`）、共通 USS（`UueSampleCommon.uss`）は `Samples/` 直下にあります。再利用する部品は `Samples/<部品名>/` に C# 型・UXML・USS を置いています。

| 部品 | 示すこと |
| --- | --- |
| `CounterView` | `Ref` と `On`。取り外してもカウントが残る |
| `TodoListView` / `TodoItem` | `Instantiate<T>` で行を足す。テンプレートは配置先の属性 |
| `LeaderboardView` / `PlayerRow` | テンプレート配置、ListView の `makeItem`、`[CreateProperty]` のバインディング |
| `BadgeCard` | 最小の UXML-first 部品 |

サンプルの PanelSettings は Scale Mode が Constant Physical Size、Reference DPI 96 です。

## テスト

Edit Mode で `Uue.Tests` を実行します。`UueElementTests` は寿命、`Ref`、`On` の付け外しを見ます。`UueTemplateTests` は `Instantiate<T>` の戻り値、props、ルート型の検査を見ます。`UueComponentTemplateTests` は部品ひな型の名前と namespace を見ます。

Editor テストや Play Mode の成功だけでは、Web ビルドでの動作確認にはなりません。
