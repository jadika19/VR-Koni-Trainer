# 📆 Schedule SoSe 24 (24-04-17 - 24-07-17)

## 2024-04-17
- planned and moderated by Benjamin Meyer/Ute Trapp
- 10:15: Introduction and Motivation Project (Ute)
- 10:30 Results Hospitation and first tests Würzburg, Video impressions, current state of the application (Benjamin) 
- 11:00 Exploration VR in 4 teams
    - 15 min current state of the VR-Koni-Trainer, each team, each member 2 operations
        - create issues for bugs and UX problems
        - first group: people with VR experience
        - last group: students who never used VR
    - explore First Encounters (game)
    - explore guides
    - create something together on the whiteboard in horizon feed
11:45 Break
12:00 4 different teams
    - start the application locally
    - 1 pair
        - understand the code
    - other pair
        - read the issues, ask questions and add comments according to our answers
        - read files in folders UX, projectManagement
12:45 teams summarize their findings, 4+5min
13:05 Discussion of ToDos for next week
13:05 ToDo until next week
    - create an issue according to training.md and assign yourself
    - work on the issue and update it regularly, track your time 
    - send and email with your skills, interests, flaws... (personal profile) to Trapp/Meyer (until Monday)
    - 

## 2024-04-24
- 10:15 experience VR of another project
- 11:00 build groups, 3 teams cross-functional
    - UX: design, evaluation, UI implementation
    - coding: design patterns, reusable code
    - quality+gitlab: unit tests, manual testing, 
    - communication+organization: communication within the team, communication with Trapp/Meyer, communication with other teams, ensures everyone is working and the team works well and focused together
- discuss and understand the semester goal of each sub team, create epics and issues
    - team preparation is responsible for the part before the user starts with the operation
        - 3 tutorial
            - understand, what should be learned in the tutorial, understand your users
            - brainstorm options for tutorials
            - evaluate different ideas
            - make a prototype and evaluate it
            - implement the tutorial
        - 2 improve overall UX
            - update logo
            - bug fixing
            - improve design
            - scalable font
            - admin user features
    - team operation is responsible to implement everything during the simulation of the operation
        - test and merge the branch masterthesis
        - fix bugs
        - make the heights adjustable
        - improvement of interaction with/handling of the snare 
        - replace magnifying glass with colposcop
        - fix bug: if you cut through the whole you get a wrong tesselation
        - replace green points with realistic cutting line (interpolation)
        - improve interior of the operation scene
        - exit button
        - ???
    - team after operation is responsible for everything after the operation
        - fix bugs of charts
        - reasonable and good charts (scaling, ...)
        - evaulate, if the tumor was extracted
        - other evaluation criteria
        - implementation of statistics
        - make extracted tumor explorable
        - save and export data (no ui)
        - add texture to removed part and remaining part
    - all teams
        - test and merge the dev branch
        - create issues and distribute them within the teams of todo.md
        - discuss and assign the issues 
        - improve the overall UX
11:15 program together
12:00 break
12:15 present and discuss the results of your team work
12:35 assign the roles within the team (srum master, ux, quality, gitlab, coding)
13:00 present and discuss your ideas for your individual project
13:20 todos for next meeting, schedule grooming meeting

## 2024-05-08 Trapp/Meyer
- 10:15 show your projects and describe shortly one part, you are proud of and what was tricky/what you planed but could not solve, 8 min
- 12:15 break
- 12:30 discuss todos, details see pdf next cloud
- 13:00 hints merge/team work in unity (Trapp)
- 13:30 end

## 2024-05-15 Meyer
- show the progress of your team on the running version within the dev or main branch
- work together
- discuss the milestones of your team
- present the milestones of your team
- present the progress

## 2024-05-22 Trapp
- show the progress of your team on the running version within the dev or main branch
- work together
- present the progress

## 2024-05-29 Meyer
- show the progress of your team on the running version within the dev or main branch
- work together
- present the progress

## 2024-06-05 Trapp 
- show the progress of your team on the running version within the dev or main branch
- work together
- present the progress
### Decisions
- UI
    - everything implemented new to be used without vr, i.e. in 2d, will use the **UI Toolkit**; Niklas will create the corresponding css file
        - reasons: Unity seems to force UI Toolkit as the future and single UI; UI Toolkit makes it easy to scale fonts and UI
    - 3d/vr UI implementation will be based on the **current VR template**
- in each team there is one person able and responsible for merge; whoever merges or plans to merge informs the others using discord; merge as often as possible into main.
- pre surgery
    - each tutorial will be implemented within a separate scene
- post surgery
    - everything of the post surgery part will be implemented in an own scnene
- surgery
    - when the surgery is finished, all data is stored in the database and the post surgery scene is loaded, i.e. the cut out object may not be taken out, but may be explored in the post surgery scene
    - ask Würzburg which information is needed related to removed degenerated tissue; store this information in the database
    
## 2024-06-12 Meyer
### Plan
- pre surgery
    - 2d ui in ui toolkit implemented
        - overview tutorial
        - introductional videos how to set up vr exist and are included into a tutorial
    - 3d tutorial implemented
- surgery
    - docu, learnings, make it easier for the next team to get into the surgery part
    - use DataManager stores the cut out object (either binary or json, binary preferred)
    - verify, all data of the cutting is written to db
    - # 269 (fix surgery does not end properly), # 257 (implement pause and start with controller), # 213 (fix double snare), # 270 (missing parts in cut out, not as accurate as it should be), # 115 (Ray was visible in surgery, although it should not be)
    - maybe: adjust height of seating
- post surgery
    - K.A.: read cut out object with DataManager, and make it explorable
    - A.D.: nice result screen in separate scene in 3d, based on data of DataManager; remove old result screen from main scene
    - nice chart in new scene in different prefab, data from DataManager
    - if time: show information, how accurate the Degenerated tissue was removed

### current status
- pre surgery:
    - 2D tutorials finished, but not merged 
    - 3D tutorial not finished, interaction with menu not working
- surgery
    - bugfixing for cutout-object ongoig, much better than before, but concave triangles are still problematic. Discussion with Wilpert ongoing, but cutout object is already usable, so lower prio 
    - Scene transfer from surgery to post-surgery seems to work, but has to be tested
    - documentation for the surgery source code finished (very brief description), not in GIT yet (Weber)
    - data management of cutout-data still ongoing, export finished (in JSON), reading work in progress (Reschke)
    - 269 fixed, 257 onoing, 213 fixed (not relevant anymore), 270 see above, 115 fixed
- post surgery
    - K.A.: test object can be loaded, rotated, scaled in single scene with UI-buttons. 
    - A.D.: removing and/or replacing old statistic menus didnt work (due to not being able to test in 3D) 
    - instead: en- & decryption of user data improved from hash to symmetric encrpytion, so that clear data _can_ be restored, done, not tested, not merged yet
    - 2D statistic: done, but still 1 bug (creation of new game objects of graph results in paused application), debugging in progress, not merged yet.
    - statistics loads data from old user DB correcty, graph scales correctly
    - LLETZ? 2 different approaches LLETZ/LEEP. LEEP is used to display score. Detailed explanation see tutorials.
    - optimal values not wanted (-> Kiesel), better: graph should include several last OPs, 1 diagram with different mean values of different amounts of OPs. 




## 2024-06-19 Meyer/Trapp Interim Presentation
- For Each Team (about 5-8 min): One person briefly presents within the running application on main-branch, what you as a team have achieved. In addition present (1 slide) how you have worked together 
on what in the past few weeks. For example, you can enter in a timeline who worked with whom on what and what the result was each time.

- Individual Presentations: Each person presents individually what they did to move the project forward, being as specific as possible. We don't want wild clicking around in Unity or marketing babble, 
but a proper presentation in which you briefly and clearly say what you have to say, about 6 min.

- Hint: Use google or another collaborative tool to create one presentation per team or one for all together, so we do not need to switch notebooks too often.

### Timetable
- 10:15: Set up VR, presentation.
- 10:25: Presentations ((13 students + 3 teams)*6 + 15 min break)
- xx:xx general rehearsal for Würzburg
- 13:10: Discuss ToDos

### Planned features for 2024-06-19
- pre surgery
    - all 2D tutorials are tested and merged into master branch
    - 3D tutorial debugging successful, tested and merged
    - complete tutorial sequence/workflow is tested
    - one team member (tbd) is responsible for preparing the Würzburg appointment (open questions, wanted feedback, user testing, etc.)   
- surgery
    - height adjustable op table (as planned last week, but not done yet)
    - writing/reading/transfer of cutout-object to post surgery finished, tested asap (needed for statistics)
    - everything is merged & tested on main!
    - Workflow how to get from surgery to statistics, tested!
    - one team member (tbd) is responsible for preparing the Würzburg appointment (open questions, wanted feedback, user testing, etc.) -> basis for further feature planning --> Name?
    - (further questions for Würzburg, texture color for cutout-object, etc.)
- post surgery 
    - Prio2: Bug fixing of VR statistics screen, tested, merged! (JK, PC)
    - Prio2: Cutout-object can be loaded, viewed, interaction (with buttons), tested, merged! (KA)
    - Prio3: encryption of user data done (AD)
    - Prio3: export of graph images done, tested, merged! (Without integration in UI yet, but usable/testable)( JK, PC)
    - Prio2: one team member (tbd) is responsible for preparing the Würzburg appointment (open questions, wanted feedback, user testing, etc.) -> basis for further feature planning --> J.K.
        - (manual) generation of test images for different graph layouts etc. 
    - Prio1: Workflow between groups! (A.D.)





## 2024-06-21
3 students + 1 prof present and test the application in Würzburg.

## 2024-06-26 Meyer
- show the progress of your team on the running version within the dev or main branch
- work together
- present the progress

goals for next week:
- preSurgery:
    - VR-Tutorial: 
        - add connection to tutorial menu
        - add lesson for height adjustable op table and player position 
        - film and add video of the operation added
        - fix the "back"-button
    - connect the tutorial menu to the main menu
    - fix ui in tutorial menu (selected buttons should stay blue)
    - add a uinified warning whenever there is a switch between vr and desktop 
    - add that menu tutorial appears only when a user is newly registered
    - figure out how a users tutorial progress can be saved in the database
    - update the documentation for the controller mapping
- surgery:
    - rework the result screen, so that the LLETZ-Score, max cutting-depth, duration of surgery and enlarged copy of the cutout are shown. The cutout slowly rotates on its own and should be interactible, so that the user can rotate it as he wishes.
    - a debug operation has been coded and is accessible per button during operation. on button press, the snare performs an operation on its own.
    - finish the deserialization of cutout mesh from database
- postSurgery:
    -new scene and crossing into and out of it
    -database overhaul and integration with graph
    -excel export added to admin export and make functional

## 2024-07-03 Trapp
- show the progress of your team on the running version within the dev or main branch
- work together
- present the progress

goals for next week:
- preSurgery:
    - bugfixing in tutorials and tutorial menu
    - Usability tests done
    - have all new texts in english too 
    - add warning to take off glasses before switching to VR
    - Wiki updated, tickets closed and leftovers in a seperate big ticket
    - fix logos
    - give the menu tutorial a makeover
- surgery:
    - finish the debug operation
    - fix the restart of operation
    - improve the handling of the magnifier
- postSurgery:
    - transition from mainmenu to 2D_statistics scene
    - can show 2 graphs in one
    - make cut out explorable

## 2024-07-10 Meyer
- show the progress of your team on the running version within the dev or main branch
- work together
- present the progress
- Course evaluation under: https://qm.h-da.de/evasys/online.php?pswd=X8FEF

## 2024-07-17 Trapp/Meyer
Final presentation