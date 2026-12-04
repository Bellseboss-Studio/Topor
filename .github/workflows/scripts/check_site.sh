#!/bin/sh
#
# check_site.sh — gates the static site published from web/.
#
# Run from anywhere:  bash .github/workflows/scripts/check_site.sh
# Exit code 1 means at least one check failed and the site must not ship.
#
# The contract this script protects lives in docs/SITE.md:
#   * one itch.io occurrence (case-insensitive), the exact store URL;
#   * no Play Store link, no advertising wording;
#   * no stale privacy claims (accounts, analytics, push, partners);
#   * one shared "last updated" date across the two legal pages and the doc;
#   * every href=, src= and srcset candidate resolves to a real file inside
#     web/: a relative reference may not climb out with "..", an absolute
#     /Topor/... reference is allowed on any page (a link to the site's own
#     file is correct at any depth), and srcset never carries an absolute path;
#   * exactly one <h1> per page, counted by occurrence and case-insensitively;
#   * the whole published tree stays under 300 KB.
#
# Attributes are extracted with python3's html.parser rather than grep/sed: it
# sees both quote styles, case-insensitive tag and attribute names, attributes
# split across lines and entities, all of which the grep-based extractor
# silently ignored. The rest of the gate stays in POSIX sh.
#
# web/.nojekyll is intentionally absent and is not gated: Pages serves the
# uploaded artifact directly and does not run Jekyll, so the marker is a no-op
# for artifact deploys. Re-add it only if the deploy ever switches back to
# branch mode.
#
# NOTE: needs GNU grep for \b.
set -u

ROOT=$(CDPATH= cd -- "$(dirname -- "$0")/../../.." && pwd) || exit 2
cd "$ROOT" || exit 2

# Attribute extraction uses python3 (on ubuntu-latest) or python (local Git Bash).
PY=$(command -v python3 || command -v python || true)
if [ -z "$PY" ]; then
  printf 'check_site: needs python3 for HTML attribute extraction\n' >&2
  exit 2
fi

WEB=web
DOC=docs/SITE.md
POLICY="$WEB/PrivacyPolicyForTOPOR.html"
TERMS="$WEB/TermsOfUse.html"
ITCH_URL=https://peryloth.itch.io/topor
EXPECTED_DATE=2026-12-04
BUDGET_KB=300

checks=0
fails=0

pass() {
  checks=$((checks + 1))
  printf '  ok    %s\n' "$1"
}

fail() {
  checks=$((checks + 1))
  fails=$((fails + 1))
  printf '  FAIL  %s\n' "$1" >&2
}

# --- 1. Required files -------------------------------------------------------
# No web/.nojekyll: see the header note. Artifact deploys never run Jekyll.
for f in "$WEB/index.html" "$WEB/404.html" "$POLICY" "$TERMS" "$WEB/assets/site.css" "$DOC"; do
  if [ -f "$f" ]; then
    pass "exists: $f"
  else
    fail "missing: $f"
  fi
done

# --- 2. itch.io: exactly one occurrence, the exact URL ----------------------
# The count is case-insensitive so a second link cannot hide behind ITCH.IO;
# the exact-href assertion is deliberately case-sensitive on the canonical URL.
itch_count=$(grep -rIio 'itch\.io' "$WEB" 2>/dev/null | wc -l | tr -d ' ')
if [ "$itch_count" -eq 1 ]; then
  pass "itch.io appears exactly once in web/ (case-insensitive)"
else
  fail "itch.io must appear exactly once in web/ (case-insensitive; found $itch_count)"
fi

itch_href=$(grep -rIoF "href=\"$ITCH_URL\"" "$WEB" 2>/dev/null | wc -l | tr -d ' ')
if [ "$itch_href" -eq 1 ]; then
  pass "the itch.io link is $ITCH_URL"
else
  fail "expected exactly one href=\"$ITCH_URL\" in web/ (found $itch_href)"
fi

# --- 3. Banned strings ------------------------------------------------------
banned() {
  label=$1
  pattern=$2
  hits=$(grep -rIinE "$pattern" "$WEB" 2>/dev/null)
  if [ -z "$hits" ]; then
    pass "no $label in web/"
  else
    fail "banned $label in web/:"
    printf '%s\n' "$hits" >&2
  fi
}

banned "Play Store link" 'play\.google\.com'
banned "market:// scheme" 'market://'
banned "advertising wording" 'anuncio|\bads?\b'
banned "stale privacy claim" 'cuenta|registro|\bpush\b|analytics|AdMob|publicidad|socio|menor'

# --- 4. One last-updated date everywhere ------------------------------------
today_from_doc=$(grep -m1 'Last updated' "$DOC" 2>/dev/null | grep -oE '[0-9]{4}-[0-9]{2}-[0-9]{2}')
if [ "$today_from_doc" = "$EXPECTED_DATE" ]; then
  pass "docs/SITE.md last updated $EXPECTED_DATE"
else
  fail "docs/SITE.md must say 'Last updated ... $EXPECTED_DATE' (found '${today_from_doc:-nothing}')"
fi

page_date() {
  grep -oE 'datetime="[0-9]{4}-[0-9]{2}-[0-9]{2}"' "$1" 2>/dev/null |
    head -1 | sed 's/^datetime="//; s/"$//'
}

for page in "$POLICY" "$TERMS"; do
  got=$(page_date "$page")
  if [ "$got" = "$EXPECTED_DATE" ]; then
    pass "$page <time> is $EXPECTED_DATE"
  else
    fail "$page <time datetime> must be $EXPECTED_DATE (found '${got:-none}')"
  fi
done

# --- 5. Size and structure --------------------------------------------------
total_bytes=$(find "$WEB" -type f -exec cat {} + 2>/dev/null | wc -c | tr -d ' ')
budget_bytes=$((BUDGET_KB * 1024))
if [ "$total_bytes" -lt "$budget_bytes" ]; then
  pass "web/ size ${total_bytes} B < ${budget_bytes} B (${BUDGET_KB} KB)"
else
  fail "web/ size ${total_bytes} B is over the ${BUDGET_KB} KB budget"
fi

for page in "$WEB"/*.html; do
  # Count occurrences, not lines: two <h1> on one line is two headings.
  # -i, because <H1> is the same element to a browser.
  h1=$(grep -oiE '<h1([[:space:]>]|$)' "$page" 2>/dev/null | wc -l | tr -d ' ')
  if [ "$h1" -eq 1 ]; then
    pass "one <h1>: $page"
  else
    fail "$page must have exactly one <h1> (found $h1 occurrences)"
  fi
done

scripts=$(grep -rIil '<script' "$WEB" 2>/dev/null)
if [ -z "$scripts" ]; then
  pass "no <script> in web/"
else
  fail "web/ must ship no JavaScript:"
  printf '%s\n' "$scripts" >&2
fi

# The two legal pages must link to each other.
if grep -qF 'href="TermsOfUse.html"' "$POLICY"; then
  pass "policy links to the terms"
else
  fail "$POLICY must link to TermsOfUse.html"
fi

if grep -qF 'href="PrivacyPolicyForTOPOR.html"' "$TERMS"; then
  pass "terms link to the policy"
else
  fail "$TERMS must link to PrivacyPolicyForTOPOR.html"
fi

# --- 6. Local references resolve --------------------------------------------
# Every href=, src= and srcset candidate must exist under web/. Relative paths
# resolve from the page's directory and may not climb out with "..". An
# absolute /Topor/... path is mapped back into web/ and is accepted on any page:
# a self-link is correct at any depth. Any other absolute path fails, and srcset
# must stay relative so a card that only works under the live mount cannot slip
# in.
TAB=$(printf '\t')

# True when target, resolved from base, climbs above web/. Depth starts at the
# page directory's own depth below web/; every ".." pops one level. "." and
# empty segments are neutral, so href="./" stays valid.
escapes_web() { # $1 page dir (web or web/...), $2 target
  base_rel=${1#"$WEB"}
  depth=0
  while [ -n "$base_rel" ]; do
    case $base_rel in
      /*) base_rel=${base_rel#/} ;;
      */*) base_rel=${base_rel#*/}; depth=$((depth + 1)) ;;
      *) depth=$((depth + 1)); base_rel= ;;
    esac
  done

  rest=$2
  while [ -n "$rest" ]; do
    case $rest in
      */*) seg=${rest%%/*}; rest=${rest#*/} ;;
      *) seg=$rest; rest= ;;
    esac
    case $seg in
      '' | .) continue ;;
      ..) depth=$((depth - 1)) ;;
      *) depth=$((depth + 1)) ;;
    esac
    if [ "$depth" -lt 0 ]; then
      return 0
    fi
  done
  return 1
}

ref_check() { # $1 page, $2 label (link|src|srcset), $3 reference
  page=$1
  label=$2
  ref=$3

  case $ref in
    '' | \#* | http://* | https://* | mailto:* | data:*) return 0 ;;
  esac

  case $ref in
    /*)
      if [ "$label" = srcset ]; then
        fail "$page has an absolute srcset candidate: $ref (srcset must be relative)"
        return 0
      fi
      case $ref in
        /Topor/*)
          base=$WEB
          target=${ref#/Topor/}
          ;;
        *)
          fail "$page has an absolute $label outside /Topor/: $ref"
          return 0
          ;;
      esac
      ;;
    *)
      base=$(dirname "$page")
      target=$ref
      ;;
  esac

  target=${target%%#*}
  target=${target%%\?*}

  if [ -z "$target" ]; then
    target=index.html
  fi
  case $target in
    */) target="${target}index.html" ;;
  esac

  if escapes_web "$base" "$target"; then
    fail "$page has a $label that escapes web/: $ref"
    return 0
  fi

  if [ -e "$base/$target" ]; then
    pass "$label resolves: $page -> $ref"
  else
    fail "$page has a broken $label: $ref (looked for $base/$target)"
  fi
}

for page in "$WEB"/*.html; do
  list=$(mktemp) || exit 2
  # html.parser lowercases tag/attribute names, accepts both quote styles and
  # reads attributes split across lines, so nothing the browser sees is missed.
  # It writes the pairs itself: stdout would translate \n to \r\n on Windows.
  "$PY" - "$page" "$list" <<'PY'
import sys
from html.parser import HTMLParser


class Refs(HTMLParser):
    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.pairs = []

    def handle_starttag(self, tag, attrs):
        for name, value in attrs:
            if value is None:
                continue
            name = name.lower()
            if name == "href":
                self.pairs.append(("link", value))
            elif name == "src":
                self.pairs.append(("src", value))
            elif name == "srcset":
                for candidate in value.split(","):
                    candidate = candidate.strip()
                    if candidate:
                        self.pairs.append(("srcset", candidate.split()[0]))

    handle_startendtag = handle_starttag


parser = Refs()
with open(sys.argv[1], encoding="utf-8", errors="replace") as handle:
    parser.feed(handle.read())
with open(sys.argv[2], "w", encoding="utf-8", newline="\n") as out:
    for kind, ref in parser.pairs:
        out.write("%s\t%s\n" % (kind, ref))
PY
  [ $? -eq 0 ] || exit 2

  while IFS="$TAB" read -r kind ref; do
    ref_check "$page" "$kind" "$ref"
  done <"$list"

  rm -f "$list"
done

# --- Summary ----------------------------------------------------------------
printf 'check_site: %d checks, %d failures\n' "$checks" "$fails"
[ "$fails" -eq 0 ] || exit 1
exit 0
