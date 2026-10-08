import sys
sys.stdout.reconfigure(encoding='utf-8')
NL = chr(10); B = chr(96)

def 读(p):
    b = open(p, 'rb').read()
    return b.decode('utf-8-sig'), b.startswith(b'\xef\xbb\xbf')

def 写(p, s, bom):
    open(p, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + s.encode('utf-8'))

def 替换(s, 旧, 新, 标签):
    旧 = 旧.replace('%BT%', B); 新 = 新.replace('%BT%', B)
    if s.count(旧) != 1:
        sys.exit('FAIL %s 计数=%d' % (标签, s.count(旧)))
    return s.replace(旧, 新)

p = '0A客户端框架/核心/界面/区域适配.cs'
s, bom = 读(p)
s = 替换(s, '/// 套用框架自带日文字典：把 17 条主题日文文案写入应用资源，覆盖已回退的基准区域文案',
 '/// 套用框架自带日文字典：把主题全部 49 条 %BT%STRING_*%BT% 日文文案写入应用资源，覆盖已回退的基准区域文案' + NL + '/// <para>覆盖范围按「中文下枚举应用资源得到的 %BT%STRING_*%BT% 键清单」对齐；升级 Ursa 后须复核该清单（见《本地化系统》）</para>', '区域适配注释')
写(p, s, bom)
print('区域适配注释 OK')

p = '项目文档/框架/开发文档/机制/本地化系统.md'
s, bom = 读(p)
i = s.index('- **已知限制**：')
j = s.index(NL, i)
新段 = s[i:j] + NL + NL + '  - **日文主题文案（框架自带补齐）**：Ursa 2.2.0 不含 ja-JP，框架先回退基准区域、再套用自带《主题语言字典_ja》（%BT%核心/资源字典/主题语言字典_ja.axaml%BT%）覆盖同名键。覆盖范围**对齐主题实际使用的 49 条 %BT%STRING_*%BT% 键**（在中文下枚举应用资源即可得到该清单）：前 17 条取自上游 ja-jp 快照，其余 32 条为框架补译；其中 %BT%STRING_PAGINATION_PAGE%BT% 上游是单个空格（会被 XAML 丢弃、露出中文），框架改用「ページ」。**维护**：升级 Ursa 后按同一清单复核；上游自带 ja-JP 后本字典与《区域适配》里的覆盖逻辑可整体删除。'
s = s[:j] + 新段 + s[j + len(NL):]
写(p, s, bom)
print('本地化系统文档 OK')
