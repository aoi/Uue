# Uue

UI Toolkit のカスタム要素で Uueコンポーネントを書くための小さな枠組みです。Uueコンポーネントは `UueElement` を継承し、見た目は UXML、振る舞いは C# に分けます。

Uueコンポーネントは **UXML-first** です。Uueコンポーネントの UXML はルート要素をその Uueコンポーネントの型にし、中に子を書きます。UI Builder ではその UXML をテンプレートとして置きます。Unity 標準の Template Instance なので、UI Builder で Uueコンポーネントの中へ入って編集し、親へ戻れます。

## インストール

Unity Package Manager の Git URL で導入します。パッケージ名は `com.design-ambience.uue` です。推奨する Unity は 6.7 以降です。

```json
{
  "dependencies": {
    "com.design-ambience.uue": "https://github.com/aoi/Uue.git"
  }
}
```

バージョンを固定する場合はタグを付けます（例: `#v0.1.0`）。

## 方針

- Uueコンポーネントの単位は、同じ名前の C# 型・UXML・USS の組です。1つのフォルダーにまとめます。
- Uueコンポーネントは、UI Builder の Library > Project > UI Documents (UXML) か Project ウィンドウから UXML を置きます。配置先には Template Instance（`TemplateContainer`）が1段入ります。
- Uueコンポーネントの子は、その Uueコンポーネントの UXML に書きます。
- 子はコンストラクターの後に入ります。子に触る処理は `OnAttach` に書きます。
- コードから作る Uueコンポーネントは `template.Instantiate<T>()` で作ります。UXML は、作る側の Uueコンポーネントが `[UxmlAttribute] VisualTreeAsset` で受け取ります。`Resources` は使いません。
- UXML 同士の参照は GUID なので、Unity のビルドが依存関係をたどって必要な UXML だけを含めます。
- ゲームロジックは Play Mode のランタイムパネルでのみ動かします。UI Builder と Edit Mode のプレビューでは `OnAttach` を呼びません。
- 実行時の画面は Panel Renderer が UXML をパネルへ載せます。Uueコンポーネントの処理は `OnAttach` / `OnDetach` に書き、MonoBehaviour の `OnEnable` でルートから子を探しません。
- ゲーム側へ自分を渡す Uueコンポーネントは、`OnAttach` で登録し、`OnDetach` で外します。

## 構成

| パス | 役割 |
| --- | --- |
| `package.json` | UPM パッケージ定義 |
| `UueElement.cs` | 基底クラス。`Ref` / `On`、ライフサイクル、アタッチされているパネル |
| `UueTemplateExtensions.cs` | コードから Uueコンポーネントを作る `Instantiate<T>` |
| `Editor/` | BEM class の確認と Uueコンポーネントひな型の作成 |
| `Samples/` | UueSample シーンとサンプルの Uueコンポーネント |
| `Tests/Editor/` | Edit Mode の単体テスト |

アセンブリは `Uue`（本体）、`Uue.Editor`、`Uue.Samples`、`Uue.Tests` です。本体はゲーム固有コードと Editor API に依存しません。

## Uueコンポーネントの書き方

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
- 1つの Uueコンポーネントの `OnAttach` / `OnDetach` / `On` の解除が例外を出しても、他の Uueコンポーネントの処理は続けます。
- ゲーム側のオブジェクトへ自分を渡すときは、`OnAttach` で登録し、`OnDetach` で外します。相手は受け取ったインスタンスを保持します。

### ライフサイクル

シーンでは Panel Renderer に画面の UXML を指定します。Play Mode でその UXML が Player パネルに付くと、各 Uueコンポーネントの `OnAttach` が呼ばれます。パネルから外れると `OnDetach` が呼ばれます。

| タイミング | 動作 |
| --- | --- |
| コンストラクター | 要素だけができる。子と `[UxmlAttribute]` はまだ無い |
| UXML の適用 | `[UxmlAttribute]` が入り、子が足される |
| `AttachToPanelEvent` | Play Mode かつ Player パネルなら `OnAttach` |
| `DetachFromPanelEvent` | `OnDetach` のあと `On` で付けたコールバックを外し、`Ref` キャッシュ破棄 |

アタッチは、Panel Renderer が画面を出したとき、Uueコンポーネントを階層へ足したとき、外した Uueコンポーネントを付け直したときに起きます。デタッチは、`RemoveFromHierarchy`、親の `Clear`、Panel Renderer の無効化や再構築で起きます。Panel Renderer を無効化してもツリーは残りますが、パネルからは外れるので `OnDetach` が走ります。再構築では `OnDetach` のあと、新しいツリーで `OnAttach` が再度走ります。

イベント登録やゲーム側への受け渡しは `OnAttach` に書き、外す処理は `OnDetach` に書きます。画面全体で、ポインタが UI の上か、入力欄にフォーカスがあるかを見るときは `UueElement.AttachedPanels` を使います。

## UXML-first

1. Uueコンポーネントのフォルダーを作り、同じ名前で C# 型・UXML・USS を置く。Project ウィンドウで **Assets > Create > Uue Component** を使うと、この3点セットを作れる。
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

- 1つの C# ファイルには1つの Uueコンポーネントだけを書きます。Uueコンポーネント専用のデータ型は同じファイルに置いてよいです（`LeaderboardView.cs` の `PlayerStanding`）。
- Uueコンポーネントの専用 class は BEM にします。ブロック名は型名を `ToElementName` と同じ規則で変換します。`TodoItem` は `todo-item`、要素は `todo-item__text`、修飾は `todo-item--selected` です。
- 同じフォルダーに同じ名前の C#・UXML・USS がある Uueコンポーネントは、Editor が専用 class を確認します。BEM でも共有 class でも `unity-` でもない名前は警告します。ソースは書き換えません。
- 画面全体の見た目は、画面の Uueコンポーネントの USS（`SampleScreen.uss`）に書きます。
- `<Style>` は UXML の冒頭に置きます。テンプレートとして置くと `TemplateContainer` に付いて中の Uueコンポーネントに効き、`Instantiate<T>` で作ると Uueコンポーネント本体へ移ります。どちらでも同じルールが当たります。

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

- 配置先で付けた `name`、class、inline style は外側の `TemplateContainer` に付きます。Uueコンポーネント本体の属性を配置先で変えるときは、UI Builder の属性オーバーライドを使います。
- Uueコンポーネント本体の見た目は、Uueコンポーネント UXML のルートに書きます。

## コードから作る Uueコンポーネント

`new T()` では子が入りません。Uueコンポーネント UXML を `Instantiate<T>` で複製します。

```csharp
[UxmlAttribute]
public VisualTreeAsset TodoItemTemplate { get; set; }

void AddItem(string text) =>
    TodoItems.Add(TodoItemTemplate.Instantiate<TodoItem>(p => p.Text = text));
```

- `Instantiate<T>` は UXML のルート要素 `T` を返します。`TemplateContainer` は挟みません。UXML 冒頭の `<Style>` は戻り値へ移します。
- ルートが1つで型が `T` でない UXML は `ArgumentException` です。
- `props` はツリーへ足す前に入るので、`OnAttach` から見えます。
- テンプレートは作る側の Uueコンポーネントの `[UxmlAttribute] VisualTreeAsset` に、UI Builder の Inspector で設定します。Uueコンポーネント UXML のルートに書けば、その Uueコンポーネントをどこに置いても付いてきます（`LeaderboardView` の `player-row-template`、`TodoListView` の `todo-item-template`）。
- テンプレートが未設定のときはエラーを出し、Uueコンポーネントを作りません。

## VS Code 拡張

Uueコンポーネントの開発を助ける VS Code 拡張があります。Marketplace は https://marketplace.visualstudio.com/items?itemName=DesignAmbience.uue です。導入と使い方は https://github.com/aoi/UueVSCode の README を見てください。

## サンプル

`Samples/UueSample.unity` を開いて Play します。シーンの画面は Panel Renderer が載せます。

共通 USS（`UueSampleCommon.uss`）は `Samples/` 直下にあります。Uueコンポーネントは `Samples/<Uueコンポーネント名>/` に C# 型・UXML・USS を置いています。画面は `SampleScreen` です。

| Uueコンポーネント | 示すこと |
| --- | --- |
| `SampleScreen` | 画面。子の Uueコンポーネントをテンプレートで置く |
| `CounterView` | `Ref` と `On`。取り外してもカウントが残る |
| `TodoListView` / `TodoItem` | `Instantiate<T>` で行を足す。テンプレートは Uueコンポーネント UXML の属性 |
| `LeaderboardView` / `PlayerRow` | テンプレート配置、ListView の `makeItem`、`[CreateProperty]` のバインディング |
| `BadgeCard` | 最小の UXML-first の Uueコンポーネント |

サンプルの PanelSettings は Scale Mode が Constant Physical Size、Reference DPI 96 です。

## テスト

Edit Mode で `Uue.Tests` を実行します。`UueElementTests` はライフサイクル、`Ref`、`On` の付け外しを見ます。`UueTemplateTests` は `Instantiate<T>` の戻り値、props、ルート型の検査を見ます。`UueComponentTemplateTests` は Uueコンポーネントひな型の名前と namespace を見ます。

Editor テストや Play Mode の成功だけでは、Web ビルドでの動作確認にはなりません。
