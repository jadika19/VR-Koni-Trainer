# **DISCLAIMER**
This file is deprecated by now! Look at the [Wiki-Entry](https://gitlab.com/darmstadt-university-of-applied-sciences-trapp/vr-koni-trainer/-/wikis/home/GitLab/Conventions) instead!

# Gitlab usage

This document defines how to use GitLab and will ensure, that the style used by all developers is the same. Using the listed conventions is mandatory!

### General Rules for the Project

- Keep the boards up to date
- Push to the directory with the actual program code (src) with Pull Reqeusts (PR) only, 
  - simple doc changes, presentations, schedules etc. can be pushed directly to the main (please
  consider the commit messages)
- Language
  - gitlab comments and commit-messages completely in English
  - issues, comments in English

### General Rules for Branches

- Every Feature should be developed in a single Branch (="Feature-Branches")
- Every Branch (that's used for development) should be updated frequently via `git merge main`
- Before a Pull Request make sure, that the code fulfills the requirements of the **Definition of Done**

### Known Limitations

Some Limitation are known as of the writing of this document and can be solved with some workarrounds.

- Filtering Lists on the Issue-Boards by multiple Labels: this can be done by using the prefixed labels, e.g. "Architecture::done" and "Design::done"

## 1. Workflow

1. Create an [issue](#5-issues) based on the template. Assign it the right [action-label](#2-boards-and-lists) and place it in the **::todo-list** of your team.

2. Move issue to **::doing**, assign the responsible developers and create a [branch based on the issue](#3-branches)   

3. Work on issue:
- Document progress via tasks
- Track effort via spent, cf. [time tracking](https://docs.gitlab.com/ee/user/project/time_tracking.html)

4. If the definition of done is met (e.g. "nice-code" is ensured) and all acceptance-critera are checked, move the issue to **::code-review** and let it review by another developer

5. After (successfull) review a **merge-request** can be created and the issue can be moved to **::merge**

6. After the **merge-request** is accepted, the issue is ready for the **sprint review**. Therefore it should be moved into **::sprint-review**

7. After the **sprint-review** the issue should be closed and moved into **::done**

8. In the first sprint each merge is checked by one of the lecturers and merged as soon as everything is ok (later merges are done by team members)
   - If something is not right, it will be noted in the code or in a comment in the merge request. 

## 2. Boards and Lists

All Issues related to the scrum-sprints should be placed inside their corresponding board. There're two boards that one should use in active development: "Architecture" and "Design".

As the names imply, the "Architecture"-board should be used by the architecture-team and the "Design"-board by the design-team.

The Boards are seperated into lists, that represent the states of the scrum cycle. Each Issue should ne placed into the list that represents its current state!

### **Updating the Boards frequently is mandatory! Developers are responsible for their assigned issues by themselves!**

All other boards shouldn't be used in the active development-process. They're either depricated or there for legacy-reasons.

As mentioned, all Labels representing the states exist twice in GitLab. The further explaination will ignore the team-specific prefix!

| State | Meaning |
|-|-|
| `::todo` | Issues is planned for the current sprint but active development hasn't stated yet |
| `::doing` | Issue is in active development |
| `::code-review` | Development of issue is done (= acceptance criteria are met), it waits for a code review by another Developer |
| `::merge` | Corresponding branch of the issue can be merged |
| `::sprint-review` | Corresponding branch of the issue is merged and the issue is taken into the sprint review |
| `::done` | Development of the Issue is done. No more steps ahead |

## 3. Branches

There's one **main**-branch that shouldn't be used for active development! All development should happen in additional branches based on their features.

All feature-branches should be created based of an existing issue and named the following way:

- Issue: "Some precise words to describe the issue", Issue #42
- Developer: Anna Otto
- **Branch-Name: ShortDescription-#42-AO**

The name of the branch should describe the Issue within a **FEW** small words!

Creating Issues based of an issue can be done this way:

[![Issue_Branch.png](https://i.imgur.com/rY0BP6J.png)](https://i.imgur.com/rY0BP6J.png)


### Dos and don'ts for branches
**Dos**
- only create branches that deal with a specific feature
- update the branch quite frequently
- let the branch live as short as possible and as long as necessary

**Don'ts**
- don't create long living branches like `dev`
- don't use commits to transfer from pc1 to pc2
- don't push every two seconds some not-working states

## 4. Naming-Conventions and Commit-Messages

In general all information should be written in english and contain only the characters [a-zAZ0-9_-].

To ensure a convinient and uniform style of commit-messages, they should be created respecting the following convention:

1. Name of the Branch
2. Action of the commit ([actions](#5-issues))
3. A short description whats done

- Branch: "MyIssue-#42-AO"
- Action: ADD
- Description: useful function added
- **Commit-message: "MyIssue-#42-AO-ADD: useful function added"**

Using the number of an issue let GitLab connect the commit to the issue

For cases that don't have any issue connected (like fixing typos in the documentation), simply use the area of the commit instead of the issue-name and number.

E.g.
**"Doc-FIX: typos fixed"**

Merge-Requests should contain the same prefix as normal commit messages with the action set to `MERGE`. The description should include the branch merged into.

**Merge-message: "MyIssue-#42-AO-MERGE: merged into main"**

When merging make shure to check **delete source branch** and **squash commits**

[![Merge_Branch.png](https://i.imgur.com/X0iMQAV.png)](https://i.imgur.com/X0iMQAV.png)

## 5. Issues

For each Task there should be an issue. As this project uses "Feature-Branches", most of the time issues should have a corresponding branch (at least if there's some active development happening). In addition the whole project-menagement should be handled via issues. Not every task in the project-management has something todo with developing software in this project. This is why Issues should be tagged with two labels:
1. Team::State ([lists](#2-boards-and-lists))
2. the action of the issue (see below)

| action | Description |
|-|-|
| `Action::ADD` | adding some new functionality |
| `Action::CHG` | changing an existing functionality |
| `Action::DEL` | removing an existing functionality |
| `Action::FIX` | fixing an existing functionality |
| `Action::REF` | refactoring existing sourcecode |
| `Action::RES` | require some research of a specific topic |

The developers working on an issue should be assigned to it.

For each issue an [issue-template](https://gitlab.com/darmstadt-university-of-applied-sciences-trapp/vr-koni-trainer/-/tree/main/.gitlab/issue_templates) should be used. Use the issue-template that fits the best.

When defining the issue, use the following points as guidelines:
- be always as precise as possible
- don't be verbose!
- use tools **markdown** provide to create visual appealing issues
  - `commands`: use backticks \` \` to highlight single commands inside the text
  - `acceptance criteria`: use \- \[ ] to create checkboxes for the acceptance criteria
  - `code-snippets`: use six \`\`\`csharp \`\`\` backticks to embrace the code-snippet. 

To get a better overview of the actual work (which will help to plan more precise during the project) one should use **Time-Tracking** inside an issue. Before start working on an issue try to **estimate** the time one will need as good as possible. Track the time needed for solving issue in smaller steps (e.g. based on the aceptance-critera of the issue!?) and comment them when entering. This allows to identify any blockers in the review.

If an issue has multiple "sub-tasks" ore more than one person is working on it, use additional **tasks** of the issue to split the work. For the **tasks** the same rules and labels as for **issues** should be applied!.

## 6. Merge Requests

Since this project has a growing complexity, it's very easy that **Merge Requests** destroy or break some existing functionality of the current project's state. Extensive testing of the state of a Merge Request is mandatory before merging into **main**.

Every Merge Request should contain the (adopted) checklist found in [merge_request_templates](https://gitlab.com/darmstadt-university-of-applied-sciences-trapp/vr-koni-trainer/-/tree/main/.gitlab/merge_request_templates). 

A Merge Request should only be accepted **IF all bulletpoints** are marked as done. If a Merge Request will break the existing Project, the Author (and also the Reviewer) will be blamed for breaking the project! 

## Helpful links

- https://docs.gitlab.com/ee/development/code_review.html
- https://www.gitkraken.com/blog/code-review
- https://blog.codacy.com/how-to-code-review-in-a-pull-request/
- https://www.pullrequest.com/blog/11-ways-to-create-pull-requests-that-are-easy-to-review/
