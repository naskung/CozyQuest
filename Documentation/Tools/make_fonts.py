# Cuts the language fonts down for the game: a fixed Bold weight from each variable font, and only the characters the
# languages need (GB2312 level 1, JIS level 1 and kana, KS X 1001 Hangul, Arabic and its presentation forms, plus every
# character in the language files). Needs Python with fontTools (pip install fonttools).
# Put the full fonts from github.com/google/fonts (ofl/notosanssc, notosansjp, notosanskr, notosansarabic) in
# Documentation/Tools/fonts-source/, then run: python3 Documentation/Tools/make_fonts.py
import os, sys
from fontTools.ttLib import TTFont
from fontTools import subset
from fontTools.varLib import instancer
here=os.path.dirname(os.path.abspath(__file__))
langdir=os.path.join(here, '../../Assets/CozyQuest/Resources/Languages/')
out=os.path.join(here, '../../Assets/CozyQuest/Imported/Fonts/')
src=os.path.join(here, 'fonts-source/')
def chars(code): return set(open(langdir+code+'.txt',encoding='utf-8').read())
def rng(a,b): return set(chr(c) for c in range(a,b+1))
def decoded(codec, first, last, row_lo, row_hi):
    s=set()
    for hi in range(row_lo,row_hi+1):
        for lo in range(0xA1,0xFF):
            try: s.add(bytes([hi,lo]).decode(codec))
            except Exception: pass
    return s
base=rng(0x20,0x7E)|rng(0xA0,0xFF)|rng(0x2000,0x206F)|set('★☆×·–—…→←✓%')
cjk_punct=rng(0x3000,0x303F)|rng(0xFF00,0xFFEF)
english=chars('en')
sets={
 'SC': base|cjk_punct|decoded('gb2312',0,0,0xB0,0xD7)|chars('zh')|english,
 'JP': base|cjk_punct|rng(0x3040,0x30FF)|rng(0x31F0,0x31FF)|decoded('euc_jp',0,0,0xB0,0xCF)|chars('ja')|english,
 'KR': base|cjk_punct|decoded('euc_kr',0,0,0xB0,0xC8)|rng(0x3130,0x318F)|chars('ko')|english,
 'Arabic': base|rng(0x0600,0x06FF)|rng(0xFB50,0xFDFF)|rng(0xFE70,0xFEFF)|chars('ar')|english,
}
def build(src, name, text, axes):
    font=TTFont(src)
    if 'fvar' in font: font=instancer.instantiateVariableFont(font, axes)
    opts=subset.Options(); opts.hinting=False; opts.layout_features=[]; opts.notdef_outline=True; opts.name_IDs=['*']
    opts.drop_tables+=['GSUB','GPOS','GDEF','BASE','JSTF','MATH','DSIG']
    sub=subset.Subsetter(opts); sub.populate(text=''.join(sorted(text))); sub.subset(font)
    font.save(out+name); print(name, os.path.getsize(out+name)//1024,'KB', len(font.getBestCmap()),'glyphs')
build(src+'NotoSansSC[wght].ttf','NotoSansSC-Bold.ttf',sets['SC'],{'wght':700})
build(src+'NotoSansJP[wght].ttf','NotoSansJP-Bold.ttf',sets['JP'],{'wght':700})
build(src+'NotoSansKR[wght].ttf','NotoSansKR-Bold.ttf',sets['KR'],{'wght':700})
build(src+'NotoSansArabic[wdth,wght].ttf','NotoSansArabic-Bold.ttf',sets['Arabic'],{'wght':700,'wdth':100})
build(src+'NotoSansJP[wght].ttf','CozySymbols.ttf',set('★☆×·–—…→←✓ '),{'wght':700})
# Every character the translations use must be in its face (or the symbols).
faces={'zh':'NotoSansSC-Bold.ttf','ja':'NotoSansJP-Bold.ttf','ko':'NotoSansKR-Bold.ttf','ar':'NotoSansArabic-Bold.ttf','th':'Mitr-SemiBold.ttf','ru':'Nunito-Bold.ttf','en':'Nunito-Bold.ttf'}
sym=set(chr(c) for c in TTFont(out+'CozySymbols.ttf').getBestCmap())
for code,face in faces.items():
    cmap=set(chr(c) for c in TTFont(out+face).getBestCmap())
    lines=[l.split(' = ',1)[1] for l in open(langdir+code+'.txt',encoding='utf-8').read().split('\n') if ' = ' in l and not l.startswith('#')]
    missing=sorted(set(''.join(lines))-cmap-sym-set('\n\r\t'))
    print(code, 'missing:', ''.join(missing)[:80])
