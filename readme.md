# Model Stats Viewer

VRChatアバターのモデル統計(頂点数・ポリゴン数・VRAM使用量・マテリアル/テクスチャ・PhysBone/Contact/Constraint・Expression Parameters・ダウンロードサイズなど)をUnityのインスペクター上に表示するエディタ拡張です。NDMF/VRCFury等の非破壊改変ワークフローにも対応し、ビルド前後の差分とVRChat公式Performance Rankの比較(Build & Compare)ができます。

## インストール

[VCC (VRChat Creator Companion)](https://vcc.docs.vrchat.com/) / [ALCOM](https://vrc-get.anatawa12.com/alcom/) にリポジトリを追加してください。

1. 以下のリンクをクリックしてリポジトリを追加
   `vcc://vpm/addRepo?url=https://vpm.bekobeko.net/index.json`
2. VCCのプロジェクト画面から "Model Stats Viewer" を追加

## 主な機能

- 頂点数・ポリゴン数・VRAM使用量の表示
- マテリアル/テクスチャ一覧と重複マテリアルの検出
- PhysBone / Contact / Constraint の集計
- Expression Parametersのbit使用量サマリー
- その他パフォーマンス項目(Bone/Light/ParticleSystem等)の集計
- アセットの健全性チェック(Read/Write設定・Mipmap Streaming等)
- ダウンロードサイズ・非圧縮サイズの表示
- NDMF Build & Compare(ビルド前後の差分・VRChat公式Performance Rank比較)
- Preferences画面での表示セクション切り替え
- 日本語/英語ローカライズ

## 動作要件

- Unity 2022.3
- VRChat SDK - Avatars 3.10.3以上
- (任意) [NDMF](https://ndmf.nadena.dev/) 1.0.0以上 - Build & Compare機能に必要

## ライセンス

[MIT License](LICENSE.md)
