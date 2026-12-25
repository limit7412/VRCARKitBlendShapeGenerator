#!/usr/bin/env bash
# 安定版が出て役目を終えたテスト版(`X.Y.Z-testN`)のリリースとタグを削除する。
#
# cleanup-prerelease.ymlから呼ばれる。手元でも`DRY_RUN=true`で対象の一覧だけを確かめられる。
#
# 削除するのは、土台のバージョン`X.Y.Z`が最新の安定版以下のテスト版である。
# 最新の安定版より新しいテスト版は、次の安定版に向けて試している最中のものなので残す。
# 例: 最新の安定版が1.2.0なら、1.1.1-test4は削除し、1.2.1-test1と1.3.0-test1は残す。
#
# この境界ではprerelease.ymlの採番を壊さない。採番が数えるのは「最新の安定版の次の
# パッチ」に付いた`-testN`だけであり、それは最新の安定版より新しいので削除の対象外になる。
#
# 環境変数:
#   REPO      対象リポジトリ(`owner/name`)。必須。
#   DRY_RUN   `false`のときだけ削除する。既定は`true`で、対象を一覧するだけ。
#   GH_TOKEN  `gh`が使うトークン。削除には"Contents: write"が要る。
set -euo pipefail
# `$(...)`の中でも`set -e`を働かせる。既定では引き継がれず、一覧の取得に失敗しても
# 空の一覧として先へ進んでしまう。
shopt -s inherit_errexit

REPO="${REPO:?対象リポジトリをowner/nameで指定すること}"
DRY_RUN="${DRY_RUN:-true}"

STABLE_PATTERN='^[0-9]+\.[0-9]+\.[0-9]+$'
TEST_PATTERN='^[0-9]+\.[0-9]+\.[0-9]+-test[0-9]+$'
PER_PAGE=100

# 一覧系のAPIを最後のページまで読み、jqの結果を1行ずつ出す。
# 1ページの件数がPER_PAGEに満たなければ、それが最後のページである。
fetch_all() {
  local endpoint="$1" filter="$2" page=1 count
  while :; do
    local body
    body=$(gh api "${endpoint}?per_page=${PER_PAGE}&page=${page}")
    jq -r "$filter" <<< "$body"
    count=$(jq 'length' <<< "$body")
    [ "$count" -eq "$PER_PAGE" ] || break
    page=$((page + 1))
  done
}

# タグを軸に対象を決める。リリースだけを見ると、リリースを持たないテスト版のタグが
# 残り続けるためである。
TAGS=$(fetch_all "repos/$REPO/tags" '.[].name')

# 起点はprerelease.ymlと同じく、最新の安定版タグ(X.Y.Z形式)にする。
LATEST=$(grep -E "$STABLE_PATTERN" <<< "$TAGS" | sort -V | tail -n 1 || true)
if [ -z "$LATEST" ]; then
  echo "::error::安定版タグ(X.Y.Z)が見つからないため、削除の境界を決められません"
  exit 1
fi

# タグ名からリリースを引くための表。行は「タグ<TAB>リリースID<TAB>prereleaseか」。
# 下書きはタグを持たないことがあり、公開されてもいないので対象にしない。
RELEASES=$(fetch_all "repos/$REPO/releases" \
  '.[] | select(.draft | not) | [.tag_name, .id, .prerelease] | @tsv')

# 土台のバージョンが最新の安定版以下かを判定する。
is_superseded() {
  local base="$1"
  [ "$(printf '%s\n%s\n' "$base" "$LATEST" | sort -V | tail -n 1)" = "$LATEST" ]
}

TARGETS=()
while IFS= read -r TAG; do
  [ -n "$TAG" ] || continue
  if is_superseded "${TAG%-test*}"; then
    TARGETS+=("$TAG")
  fi
done < <(grep -E "$TEST_PATTERN" <<< "$TAGS" | sort -V || true)

echo "最新の安定版: $LATEST"
echo "削除対象のテスト版: ${#TARGETS[@]}件 (DRY_RUN=$DRY_RUN)"

DELETED=0
SKIPPED=0
for TAG in "${TARGETS[@]+"${TARGETS[@]}"}"; do
  RELEASE_ID=""
  IS_PRERELEASE=""
  while IFS=$'\t' read -r R_TAG R_ID R_PRE; do
    if [ "$R_TAG" = "$TAG" ]; then
      RELEASE_ID="$R_ID"
      IS_PRERELEASE="$R_PRE"
      break
    fi
  done <<< "$RELEASES"

  # テスト版の名前を持つのに安定版として公開されているリリースは、手で昇格させた
  # ものと考えられる。意図して残された可能性があるので、タグごと触らない。
  if [ -n "$RELEASE_ID" ] && [ "$IS_PRERELEASE" != "true" ]; then
    echo "::warning::$TAG はプレリリースではないため削除しません"
    SKIPPED=$((SKIPPED + 1))
    continue
  fi

  if [ "$DRY_RUN" != "false" ]; then
    if [ -n "$RELEASE_ID" ]; then
      echo "削除予定: $TAG (リリースとタグ)"
    else
      echo "削除予定: $TAG (タグのみ)"
    fi
    continue
  fi

  # リリース、タグの順に消す。タグを先に消すと、リリースの削除に失敗したときに
  # タグを失ったリリースが公開されたまま残る。
  if [ -n "$RELEASE_ID" ]; then
    gh api -X DELETE "repos/$REPO/releases/$RELEASE_ID" > /dev/null
  fi
  gh api -X DELETE "repos/$REPO/git/refs/tags/$TAG" > /dev/null
  echo "削除: $TAG"
  DELETED=$((DELETED + 1))
done

if [ "$SKIPPED" -gt 0 ]; then
  echo "プレリリースではないため残したもの: ${SKIPPED}件"
fi

if [ -n "${GITHUB_OUTPUT:-}" ]; then
  {
    echo "deleted=$DELETED"
    echo "latest=$LATEST"
  } >> "$GITHUB_OUTPUT"
fi
