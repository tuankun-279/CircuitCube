# Telling real players from test installs in Firebase Analytics

## What the game sends

- Every event has the parameter `channel`: `editor`, `dev`, `testlab`, `sideload` or `play`. The Editor never sends
  events.
- The user properties `build_channel` and `app_version` (versionName, for example `1.6.0`) are set at startup. From
  1.6.0 the queued user properties are sent before the queued startup events, so the first events carry them too.
  Before 1.6.0 the first events of a session could lack `build_channel`.
- `app_launch` has the params `version` and `installer`.

## How the channel is picked

`ChannelRules.Pick` checks in this order:

1. Editor: `editor`.
2. Firebase Test Lab and the Play pre-launch robots (system setting `firebase.test.lab`): `testlab`.
3. A development build: `dev`.
4. The installer: `com.android.vending` gives `play`, anything else gives `sideload`.

## Closed test versus production

Closed test and production installs both come from Google Play (installer `com.android.vending`), so the device cannot
tell them apart. Play gives the app no track name.

Options considered:

- **(a) A build flag set by the Build menu.** Rejected. Play promotes the same AAB from closed testing to production,
  so production players would carry the closed-test flag. It would need two uploads with different version codes.
- **(b) A server-side tester list.** Rejected. It needs tester account data, which is not wanted.
- **(c) Separate by version and date in BigQuery. Recommended, no code.**
  - Before the production rollout date of a version, only testers can run it: `channel = play` and
    `app_info.version` = that version.
  - From the rollout date on, use the `first_open` date and the version history of the device: a device that ran that
    version before the rollout date is a tester.

Example (placeholders: `<GCP_PROJECT_ID>`, `<BIGQUERY_DATASET>`, `<ROLLOUT_DATE>` as YYYYMMDD). It lists the devices
that ran 1.6.0 before the rollout, that is the testers:

```sql
SELECT DISTINCT user_pseudo_id AS tester
FROM `<GCP_PROJECT_ID>.<BIGQUERY_DATASET>.events_*`
WHERE _TABLE_SUFFIX < '<ROLLOUT_DATE>'
  AND app_info.version = '1.6.0'
  AND (SELECT value.string_value FROM UNNEST(event_params) WHERE key = 'channel') = 'play';
```

Players are the other `channel = play` devices. For example, keep an event row only when its `user_pseudo_id` is not in
the list above. Change `1.6.0` to the version you are looking at. See also `Packages/com.studio.player-tracking/Sql/closed-test.sql`
and `real-devices-daily.sql`.

## Firebase console

- Filter reports, or build an audience, on the user property `build_channel = play`.
- To see `build_channel` and `app_version` in reports, register both as custom dimensions (scope: user) in
  Analytics > Custom definitions. BigQuery has them without that step.
