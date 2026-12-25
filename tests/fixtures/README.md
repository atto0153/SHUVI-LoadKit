# Field regression fixture

Reduced and de-identified field data from a 600-second recording. Only the numerical present intervals, GPU-active times, relative QPC ticks (10 MHz, arbitrary positive offset), power and utilization remain. Application, PID, swapchain, and device identity are placeholders. No absolute dates, original identifiers, logs, paths or event XML are supplied. Clock-reason fields were not captured in the source case.

Expected: the primary swapchain's approximately 74-second slower level appears in the representative incident index, and its power/active correlation is detected. A copy with flat 130 W power must not produce a power candidate. Synthetic-load mode must skip power correlation. This tests detection, not diagnosis.
