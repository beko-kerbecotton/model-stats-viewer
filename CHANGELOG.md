# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.1] - 2026-07-23

### Fixed

- `vpmDependencies`のVRC SDK/NDMFバージョン指定を固定値から`>=`範囲指定に変更

## [0.1.0] - 2026-07-23

### Added

- インスペクターへのモデル統計表示(頂点数・ポリゴン数・VRAM使用量)
- マテリアル/テクスチャ一覧と重複マテリアル検出
- PhysBone / Contact / Constraint の集計とジャンプ表示
- Expression Parametersのbit使用量サマリー
- その他パフォーマンス項目(Bone/Light/ParticleSystem等)の集計
- アセットの健全性チェック(Read/Write設定・Mipmap Streaming等の警告)
- ダウンロードサイズ・非圧縮サイズの表示
- NDMF Build & Compare(ビルド前後の差分・VRChat公式Performance Rank比較)
- Preferences画面でのセクション表示ON/OFFと開発者モード切り替え
- 日本語/英語ローカライズ
