# Steer log

Turn on in Settings > Display, "Steer Log" (LOG button). Off by default. Every field gets its own log, three files in the `Logs` folder of the AgOpenGPS documents folder:

- `Steer_<field>_<date>_<time>_cycles.csv`: one line for every GPS cycle
- `Steer_<field>_<date>_<time>_settings.csv`: all settings at the start, then every change
- `Steer_<field>_<date>_<time>_turns.csv`: the way of every calculated turn

When the field or the program is closed, or the log is turned off, all go into `Steer_<field>_<date>_<time>.zip`. Without an open field the name has no `<field>`. The csv files are deleted only when the zip is complete. What a crash or a power cut left behind is zipped at the next start.

At the start of the program the oldest `Steer_*.zip` files are deleted while the `Logs` folder is larger than 1 GB. Other files are never deleted. Zipping and deleting are done in the background; when the program closes it waits for them, two minutes at most.

Comma separated, decimal point, UTF-8. `time_utc` and `t_s` (seconds since the start) are the same clock in all files. An empty value means it was not there, for example no IMU or no line. About 15 MB in an hour at 10 Hz before zipping.

The files are written by a thread of their own and flushed about every second. If the disk is too slow, lines are dropped and counted instead of holding up the steering. The count is in the event log.

## Settings file

`what` is `start` or `change`. Groups: `Vehicle`, `Tool` and `Program` are all fields of the settings classes, `Profile` is the loaded profile, `Live` is what guidance and the steer module use at this moment (a slider works at once, the setting follows when it is saved). `isobusSections` in `Live` is True while the real state of the sections comes from the ISOBUS implement; otherwise it is calculated with the delays that are set. Changes are looked for every half second.

Never written: the AgShare key and the place of the simulator. The cycles have only local coordinates in metres, no latitude and longitude. The name of the last field is in the settings.

## Cycle file

| Column | Meaning |
| --- | --- |
| `cycle_ms` | whole cycle with drawing, as measured, not smoothed and not limited |
| `guidance_ms` | line and steer angle calculation |
| `until_sent_ms` | from the start of the cycle until the steer command was sent |
| `log_ms` | what the log itself took in the cycle before, not part of `cycle_ms` |
| `gps_interval_ms` | since the cycle before |
| `fix_e`, `fix_n` | position as it came, before the roll correction, metres |
| `altitude`, `fix_quality`, `satellites`, `hdop`, `age_s` | from the receiver |
| `speed_kmh`, `avg_speed_kmh` | |
| `gps_heading`, `imu_heading`, `imu_offset`, `heading` | degrees, `heading` is the one that is used |
| `roll`, `pitch`, `yaw_rate`, `roll_shift_m` | `roll` after zero and filter |
| `reverse` | 1 is yes, as in all yes/no columns |
| `pivot_*`, `steer_*`, `tank_*`, `tool_*` | rear axle, front axle, tank and tool, metres and degrees |
| `steer_on`, `steer_switch`, `work_switch` | the switches are the state of the input |
| `free_drive`, `uturn`, `contour`, `stanley` | what is active |
| `track`, `track_mode`, `path`, `same_way` | selected track, its `TrackMode`, how many passes away, driving in its direction |
| `distance_mm`, `heading_error` | from the line, as guidance calculated it |
| `look_ahead_m`, `goal_e`, `goal_n`, `radius_m` | Pure Pursuit only |
| `integral_m` | |
| `angle_wanted`, `angle_sent` | degrees, they differ in the dead zone |
| `status_sent`, `dead_zone` | |
| `angle_actual`, `pwm`, `sensor` | from the steer module |
| `sections` | `s` and a digit for every section, from left to right, for example `s00133320` |
| `section_mode` | main switch of the sections: 0 off, 1 auto, 2 manual |

The digits of `sections`:

| Digit | Asked for | Really on |
| --- | --- | --- |
| 0 | no | no |
| 1 | yes | no |
| 2 | no | yes |
| 3 | yes | yes |

Cycles that end early (first fixes, no heading yet) have no line.

## Turn file

The way of a turn as the program would drive it, one line for every point. Written once when it is ready, with a new number when it is calculated again, for example for the other side. Also when steering is off or the turn is driven by hand. Without automatic U turn nothing is calculated for the log. A turn that was already there when the log began is written at the start.

| Column | Meaning |
| --- | --- |
| `turn` | number of the turn in this log |
| `source` | `auto` calculated ahead, `manual` started with the button on the screen |
| `left` | 1 is to the left, 0 to the right |
| `point` | number of the point, from 1 |
| `e`, `n`, `heading` | metres and degrees, as in the cycle file |
