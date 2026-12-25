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
#   GH_TOKEN  `gh`が使うトークン。削除には"Contents: write"、実行中のプレリリース作成を
#             待つために"Actions: read"が要る。
#   PRERELEASE_WORKFLOW  テスト版を作るワークフローのファイル名。既定は`prerelease.yml`。
#   WAIT_TIMEOUT         プレリリース作成の完了を待つ上限の秒数。既定は600。
set -euo pipefail
# `$(...)`の中でも`set -e`を働かせる。既定では引き継がれず、一覧の取得に失敗しても
# 空の一覧として先へ進んでしまう。
shopt -s inherit_errexit

REPO="${REPO:?対象リポジトリをowner/nameで指定すること}"
DRY_RUN="${DRY_RUN:-true}"
PRERELEASE_WORKFLOW="${PRERELEASE_WORKFLOW:-prerelease.yml}"
WAIT_TIMEOUT="${WAIT_TIMEOUT:-600}"
WAIT_INTERVAL="${WAIT_INTERVAL:-15}"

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

DELETED=0
LATEST=""

# 削除の件数は、途中で失敗して終了する場合にも書き出す。
# 呼び出し元はこの件数を見てVPMリスティングの再生成を通知する。失敗時に書き出さないと、
# 既に消したリリースのzipを指すURLが、通知されないままリスティングに残る。
write_outputs() {
  if [ -n "${GITHUB_OUTPUT:-}" ]; then
    {
      echo "deleted=$DELETED"
      echo "latest=$LATEST"
    } >> "$GITHUB_OUTPUT"
  fi
}
trap write_outputs EXIT

# 実行中のプレリリース作成が終わるまで待つ。
#
# 安定版の公開より前に始まったプレリリース作成は、公開前のタグ一覧から採番するので、
# いま公開された安定版と同じ土台のテスト版を作る。それは削除の対象になる。
# 待たずに進めると、zipを添付している最中のリリースを消して作成側を失敗させるか、
# 一覧を取得したあとに作られたテスト版を取りこぼす。
#
# 待つのは一覧の取得より前の1回だけで足りる。この掃除が始まった時点で新しい安定版の
# タグは存在するため、以後に始まるプレリリース作成は削除の対象外のテスト版しか作らない。
wait_for_prerelease_runs() {
  local waited=0 active
  while :; do
    active=$(gh api "repos/$REPO/actions/workflows/$PRERELEASE_WORKFLOW/runs?per_page=30" \
      --jq '[.workflow_runs[] | select(.status != "completed")] | length')
    [ "$active" -gt 0 ] || return 0
    if [ "$waited" -ge "$WAIT_TIMEOUT" ]; then
      echo "::error::プレリリース作成が${WAIT_TIMEOUT}秒待っても終わらないため中止します。終わってから手動で実行し直してください"
      exit 1
    fi
    echo "実行中のプレリリース作成(${active}件)の完了を待ちます"
    sleep "$WAIT_INTERVAL"
    waited=$((waited + WAIT_INTERVAL))
  done
}

if [ "$DRY_RUN" = "false" ]; then
  wait_for_prerelease_runs
fi

# タグを軸に対象を決める。リリースだけを見ると、リリースを持たないテスト版のタグが
# 残り続けるためである。
TAGS=$(fetch_all "repos/$REPO/tags" '.[].name')

# 起点はprerelease.ymlと同じく、最新の安定版タグ(X.Y.Z形式)にする。
LATEST=$(grep -E "$STABLE_PATTERN" <<< "$TAGS" | sort -V | tail -n 1 || true)
if [ -z "$LATEST" ]; then
  echo "::error::安定版タグ(X.Y.Z)が見つからないため、削除の境界を決められません"
  exit 1
fi

# タグ名からリリースを引くための表。行は「タグ<TAB>リリースID<TAB>prereleaseか<TAB>下書きか」。
RELEASES=$(fetch_all "repos/$REPO/releases" \
  '.[] | [.tag_name, .id, .prerelease, .draft] | @tsv')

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

SKIPPED=0
for TAG in "${TARGETS[@]+"${TARGETS[@]}"}"; do
  RELEASE_ID=""
  IS_PRERELEASE=""
  IS_DRAFT=""
  while IFS=$'\t' read -r R_TAG R_ID R_PRE R_DRAFT; do
    if [ "$R_TAG" = "$TAG" ]; then
      RELEASE_ID="$R_ID"
      IS_PRERELEASE="$R_PRE"
      IS_DRAFT="$R_DRAFT"
      break
    fi
  done <<< "$RELEASES"

  # 下書きは公開前の作業中のものなので、タグごと触らない。
  # 下書きだけを避けてタグを消すと、下書きは参照先のタグを失う。
  if [ "$IS_DRAFT" = "true" ]; then
    echo "::warning::$TAG は下書きのリリースが参照しているため削除しません"
    SKIPPED=$((SKIPPED + 1))
    continue
  fi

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
  #
  # 件数は最初の削除が通った時点で数える。続くタグの削除で失敗しても、リリースは
  # 既に消えていて、リスティングの再生成が要る。
  if [ -n "$RELEASE_ID" ]; then
    gh api -X DELETE "repos/$REPO/releases/$RELEASE_ID" > /dev/null
    DELETED=$((DELETED + 1))
    gh api -X DELETE "repos/$REPO/git/refs/tags/$TAG" > /dev/null
  else
    gh api -X DELETE "repos/$REPO/git/refs/tags/$TAG" > /dev/null
    DELETED=$((DELETED + 1))
  fi
  echo "削除: $TAG"
done

if [ "$SKIPPED" -gt 0 ]; then
  echo "下書きまたは安定版のため残したもの: ${SKIPPED}件"
fi
