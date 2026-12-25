"""FreeDict eng-tur.tei -> assets/en-tr.tsv.gz   (word TAB meaning|meaning TAB meaning|... ; one tab per homograph)"""
import collections, gzip, html, re, sys

src, dst = sys.argv[1:3]
words = collections.OrderedDict()
for entry in re.findall(r"<entry.*?</entry>", open(src, encoding="utf-8").read(), re.S):
    word = html.unescape(re.search(r"<orth>(.*?)</orth>", entry, re.S).group(1)).strip().lower()
    out, stop = [], False
    for quote in re.findall(r"<quote>(.*?)</quote>", entry, re.S):
        quote = re.sub(r"\s+", " ", html.unescape(quote))
        quote = re.sub(r"\([^)]*\)?|^[^(]*\)", "", quote)          # notes such as (den.) and broken halves
        quote = re.sub(r"(?<=[a-zçğıöşü])I|I(?=[a-zçğıöşü]{2})", "l", quote)  # scanning errors in the source
        quote = quote.replace("lll", "llı")
        for part in re.split(r"[.;:,] ?", quote):
            part = part.strip(" .,;:-")
            if re.search(r"\b" + re.escape(word), part.lower()) and len(word) > 2:
                stop = True                                        # English phrases start here
                break
            if 1 < len(part) <= 40 and part not in out and not re.search(r"[()\d]", part):
                out.append(part)
        if stop:
            break
    if out:
        words.setdefault(word, []).append("|".join(out[:8]))
with gzip.GzipFile(dst, "wb", 9, mtime=0) as f:
    f.write("\n".join(w + "\t" + "\t".join(s) for w, s in words.items()).encode("utf-8"))
print(len(words), "words")
