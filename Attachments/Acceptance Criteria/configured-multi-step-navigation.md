\# Support configured multi-step navigation to Battle Preparation



OmniAppium #62 verified one navigation step on a physical Android device.

This issue extends that flow so a single configuration can define an

ordered route with a destination check after each click.



Start on Main City Page 2.



| Step | Click target | Destination evidence |

| --- | --- | --- |

| 1 | 試練塔 | Top-left title reads 武將試練 |

| 2 | 蜀國試練 card | Top-left title reads 蜀國試練 |

| 3 | 挑戰 | Top-left title reads 戰前準備 |



\## Acceptance criteria



\- One configuration defines all three steps, including each click target

&#x20; and its expected destination marker.

\- Each step dispatches exactly one click after identifying a unique target.

&#x20; The next step starts only after OCR verifies the current destination on

&#x20; a post-click screenshot.

\- For step 2, the 蜀國試練 card label on the source screen cannot satisfy

&#x20; the destination check. Check the top-left page title.

\- If a target is missing or ambiguous, stop before clicking that step.

&#x20; If the destination cannot be verified, stop before dispatching the next step.

\- After verifying 戰前準備, finish the workflow with zero clicks on 開始挑戰.

\- Verify the targets and destination markers offline using the four supplied

&#x20; screenshots. Then record one USB device run showing the click count,

&#x20; destination verification, and final stop.



Related: OmniAppium #62
