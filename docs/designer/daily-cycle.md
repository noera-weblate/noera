# Daily cycle

Read this before designing anything that spans more than one day, or that touches who is an **Applicant** or a **Worker**. Decided in #21.

Each day starts over. Loops that carry state across days are not designed yet; they will add their own terms and rules.

## Workers

- Being a **Worker** lasts only the day the player accepted the **Applicant**. A **Worker** who comes back on a later day arrives as an **Applicant** and goes through a new **Inspection**.
- Within the day, being a **Worker** is never re-checked or revoked. **Inspection** does the filtering; assigning **Workers** to **Gigs** is a separate loop.
- An assignment to a **Gig** lasts only that day. The next day brings new **Inspections** and new assignments.

## Inspections

- A person goes through at most one **Inspection** a day. A rejected **Applicant** does not come back the same day.
- Each **Inspection** treats the **Applicant** as someone the **Labour Agency** has never seen: earlier **Inspections** play no part in it. Most **Applicants** are procedurally generated, so few come back.

## Open

These rules apply to everyone for now. A term for workers who are not procedurally generated, and any exceptions for them, wait for #24.
