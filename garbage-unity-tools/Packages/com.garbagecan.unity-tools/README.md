# Garbage Unity Tools

GARBAGECAN の Unity Editor 拡張ツール集。VPM（VCC / ALCOM）でインストールできます。

## 収録ツール（メニュー: Tools > Garbage Unity Tools）

- **Asset Date Organizer** — アセットをインポートした日時を記録し、日付ごとに表示。
  「表示順」で新しく追加した順 / 古く追加した順 / 名前順に切り替え可能。
  記録は `ProjectSettings/AssetImportDates.json` に保存される。
- **Hierarchy Components** — Hierarchy の各オブジェクト行の右側に、
  付いているコンポーネントのアイコンを表示する（有効/無効・Transform表示の切替あり）。
- **Package Batch Importer** — フォルダ内の .unitypackage をまとめて順番にインポートする。

## 注意

- Editor 専用（ビルドには含まれない）
- 以前の単体版（AssetDateOrganizer / HierarchyComponents / PackageBatchImporter）を
  Assets に入れている場合は、重複するので削除してから使うこと
