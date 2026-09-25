# Fonts

| Font | Weights | Licence | Source |
|---|---|---|---|
| Nunito | Bold (700), ExtraBold (800) | SIL Open Font License 1.1 (`OFL - Nunito.txt`) | [google/fonts](https://github.com/google/fonts/tree/main/ofl/nunito), cut to static weights from the variable font |

The OFL allows the font to be bundled and embedded in a game, including a commercial one; it may not be sold on its own.
| Mitr | Medium (500), SemiBold (600) — Thai and Latin | SIL Open Font License 1.1 (`OFL-Mitr.txt`) | [google/fonts](https://github.com/google/fonts/tree/main/ofl/mitr), unchanged |
| Noto Sans SC, JP, KR | Bold (700) — Chinese, Japanese, Korean | SIL Open Font License 1.1 (`OFL-NotoSansCJK.txt`) | [google/fonts](https://github.com/google/fonts/tree/main/ofl/notosanssc) (and `notosansjp`, `notosanskr`), cut to Bold from the variable fonts and subset: GB2312 level 1, JIS level 1 with kana, KS X 1001 Hangul, plus every character in the language files |
| Noto Sans Arabic | Bold (700) | SIL Open Font License 1.1 (`OFL-NotoSansArabic.txt`) | [google/fonts](https://github.com/google/fonts/tree/main/ofl/notosansarabic), cut to Bold and subset to Arabic, its presentation forms and Latin |
| Cozy Symbols | ★ ☆ × · – — … → ← ✓ | SIL Open Font License 1.1 (`OFL-NotoSansCJK.txt`) | Eleven symbols cut from Noto Sans JP Bold, a fallback for every face |

The subsets are made with fontTools by `Documentation/Tools/make_fonts.py`: if a
translation uses a character that is missing, re-run the subset with the new language files.
