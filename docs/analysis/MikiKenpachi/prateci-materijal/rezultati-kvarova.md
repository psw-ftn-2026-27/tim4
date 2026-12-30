# Rezultati po kvaru

Ukupno 93: uhvaćeno 65, neuhvaćeno 24, ne računa se 4.

Naveden je prvi test koji je pao.

| Oznaka | Fajl | Kvar | Ishod | Test |
|---|---|---|---|---|
| E01 | TourExecution.cs | provera pozicije ne beleži aktivnost | uhvaćen | jedinični: ExecutionHistoryTests.Session_in_progress_lasts_until_its_last_activity_and_does_not_count_in_the_completion_percent |
| E02 | TourExecution.cs | pozicija se beleži i u završenoj turi | uhvaćen | jedinični: TourWalkingTests.Check_does_not_change_a_completed_session |
| E03 | TourExecution.cs | tačka se dostiže i van ture u toku | uhvaćen | jedinični: TourExecutionTests.Abandoned_session_cannot_reach_key_points_any_more |
| E04 | TourExecution.cs | ista tačka se dostiže dvaput | uhvaćen | jedinični: TourExecutionTests.Key_point_that_is_already_reached_cannot_be_reached_again |
| E05 | TourExecution.cs | tačka se dostiže van redosleda plana | uhvaćen | jedinični: PathPlanningTests.Key_point_that_is_not_next_in_the_plan_cannot_be_reached |
| E06 | TourExecution.cs | tura bez plana se nikad ne završava | uhvaćen | jedinični: TourResumingTests.Completed_session_cannot_be_resumed |
| E07 | TourExecution.cs | tura sa planom se nikad ne završava | uhvaćen | jedinični: PathPlanningTests.Key_points_are_reached_in_the_order_of_the_plan_and_a_replaced_one_at_its_alternative |
| E08 | TourExecution.cs | ne beleži se vreme završetka | uhvaćen | jedinični: TourWalkingTests.Reaching_the_last_key_point_completes_the_session_at_that_time |
| E09 | TourExecution.cs | prijavljuje se mesto koje nije sledeće | uhvaćen | jedinični: PathPlanningTests.Only_the_next_place_of_the_plan_can_be_reported_so_a_repeated_report_drops_nothing_more |
| E10 | TourExecution.cs | prijava se ne vodi kao turistina | uhvaćen | integracioni: TourExecutionsQueryTests.Tourist_is_warned_about_a_place_another_tourist_reported_today |
| E11 | TourExecution.cs | prihvaćeno zatvoreno mesto se ne pamti | uhvaćen | integracioni: TourReplanningCommandTests.Accepted_change_replaces_the_reported_place_and_is_not_a_new_report |
| E12 | TourExecution.cs | zadržavanje plana ne beleži aktivnost | **neuhvaćen** |  |
| E13 | TourExecution.cs | plan se zadržava i kad ga nema | uhvaćen | integracioni: TourReplanningCommandTests.Change_cannot_be_answered_in_a_session_without_a_plan(url: |
| E14 | TourExecution.cs | preostalo trajanje ne uzima u obzir dostignute tačke | **neuhvaćen** |  |
| E15 | TourExecution.cs | izazov zaključava priču zamenske tačke | **neuhvaćen** |  |
| E16 | TourExecution.cs | izazov zaključava poslednju tačku | uhvaćen | jedinični: StoryUnlockingTests.Story_of_the_last_stop_of_the_plan_needs_no_solved_challenge |
| E17 | TourExecution.cs | odbijena izmena autora važi samo jedan dan | **neuhvaćen** |  |
| E18 | TourExecution.cs | odbijena prijava važi zauvek, a ne samo taj dan | **neuhvaćen** |  |
| E19 | TourExecution.cs | završena tura se napušta | uhvaćen | jedinični: TourExecutionTests.Abandoned_session_cannot_be_abandoned_again |
| E20 | TourExecution.cs | nastavlja se tura koja nije napuštena | uhvaćen | jedinični: TourResumingTests.Completed_session_cannot_be_resumed |
| E21 | TourExecution.cs | pauza se ne beleži | uhvaćen | jedinični: ExecutionHistoryTests.Pause_counts_neither_in_the_duration_nor_in_the_walked_distance |
| E22 | TourExecution.cs | nastavak ne beleži aktivnost | uhvaćen | jedinični: TourResumingTests.Resumed_session_is_in_progress_again_with_its_reached_key_points_and_the_pause_recorded |
| E23 | TourExecution.cs | u završenoj turi se sluša svaka priča | uhvaćen | jedinični: NarrationListeningTests.Completed_session_records_no_listening_to_the_stories_of_earlier_key_points |
| E24 | TourExecution.cs | detalj se nalazi u napuštenoj turi | uhvaćen | jedinični: TourExecutionTests.Detail_cannot_be_found_in_an_abandoned_session |
| E25 | TourExecution.cs | detalj se nalazi na nedostignutoj tački | uhvaćen | jedinični: TourExecutionTests.Detail_of_a_key_point_that_is_not_reached_cannot_be_found |
| E26 | TourExecution.cs | isti detalj se nalazi dvaput | uhvaćen | jedinični: TourExecutionTests.Detail_that_is_already_found_cannot_be_found_again_in_the_same_session |
| E27 | TourExecution.cs | priča se otključava van ture u toku | uhvaćen | jedinični: TourExecutionTests.Story_is_not_unlocked_in_a_session_that_is_not_in_progress |
| E28 | TourExecution.cs | priča se otključava na nedostignutoj tački | uhvaćen | jedinični: TourExecutionTests.Story_of_a_key_point_not_reached_in_the_session_is_not_unlocked |
| E29 | TourExecution.cs | priča se otključava dvaput | uhvaćen | jedinični: TourExecutionTests.Story_of_an_already_unlocked_key_point_is_not_unlocked_again |
| E30 | TourExecution.cs | pauze ulaze u trajanje ture | uhvaćen | jedinični: ExecutionHistoryTests.Pause_counts_neither_in_the_duration_nor_in_the_walked_distance |
| E31 | TourExecution.cs | izmena plana ne beleži aktivnost | **neuhvaćen** |  |
| E32 | TourExecution.cs | tura ostaje u toku kad nema više mesta | uhvaćen | jedinični: TourResumingTests.Session_abandoned_because_no_place_is_left_in_its_plan_cannot_be_resumed |
| E33 | TourExecution.cs | tura bez obiđene tačke se računa kao završena | uhvaćen | jedinični: PathPlanningTests.Session_without_places_left_is_completed_only_when_a_key_point_was_reached(reachedCount: |
| V01 | TourExecution.cs | istovremena otključavanja se prepisuju | uhvaćen, nepouzdano | 12/12 kada se test pušta sam, 0/1 u zajedničkom pokretanju |
| V02 | TourExecution.cs | istovremene izmene plana se prepisuju | **neuhvaćen** |  |
| V03 | TourExecution.cs | istovremena nalaženja detalja se prepisuju | **neuhvaćen** |  |
| V04 | TourExecution.cs | istovremeno napuštanje se prepisuje | **neuhvaćen** |  |
| S01 | TourStarting.cs | pokreće se neobjavljena tura | **neuhvaćen** |  |
| S02 | TourStarting.cs | pokreće se nekupljena tura | uhvaćen | jedinični: TourStartingTests.Archived_tour_the_tourist_has_not_bought_cannot_be_started |
| S03 | TourStarting.cs | pokreće se tura sa manje od dva mesta | uhvaćen | jedinični: TourStartingTests.Tour_whose_plan_has_fewer_than_two_places_cannot_be_started |
| S04 | TourStarting.cs | nova tura pored druge u toku | uhvaćen | jedinični: TourStartingTests.Tourist_cannot_start_a_tour_while_a_session_of_another_tour_is_in_progress |
| S05 | TourStarting.cs | kupljena arhivirana tura ne može da se pokrene | uhvaćen | jedinični: TourStartingTests.Bought_archived_tour_can_be_started |
| S06 | TourStarting.cs | izostavljena mesta se ne pamte pri pokretanju | **neuhvaćen** |  |
| R01 | TourResuming.cs | nastavlja se refundirana tura | uhvaćen | jedinični: TourResumingTests.Session_of_a_tour_the_tourist_no_longer_owns_cannot_be_resumed |
| R02 | TourResuming.cs | nastavlja se tura pored druge u toku | uhvaćen | jedinični: TourResumingTests.Session_cannot_be_resumed_while_another_tour_is_in_progress |
| R03 | TourResuming.cs | nastavlja se starija izvedba | uhvaćen | jedinični: TourResumingTests.Only_the_last_session_of_a_tour_can_be_resumed |
| R04 | TourResuming.cs | nastavlja se tura bez preostalih mesta | uhvaćen | jedinični: TourResumingTests.Session_abandoned_because_no_place_is_left_in_its_plan_cannot_be_resumed |
| R05 | TourResuming.cs | granica od 7 dana isključuje tačno 7 dana | uhvaćen | jedinični: TourResumingTests.Session_can_be_resumed_exactly_seven_days_after_its_last_activity |
| R06 | TourResuming.cs | nastavak je moguć do 8 dana | uhvaćen | jedinični: TourResumingTests.Session_cannot_be_resumed_more_than_seven_days_after_its_last_activity |
| U01 | StoryUnlocking.cs | otključavanje sa pogrešnom turom | ne računa se (bez vidljive razlike) |  |
| U02 | StoryUnlocking.cs | otključava se priča koja nije zaključana | **neuhvaćen** |  |
| U03 | StoryUnlocking.cs | neaktivan izazov se vodi kao rešen | uhvaćen | jedinični: StoryUnlockingTests.Challenge_that_is_no_longer_active_unlocks_the_story_without_solving(isCompleted: |
| U04 | StoryUnlocking.cs | priča se otključava bez rešenog izazova | uhvaćen | jedinični: StoryUnlockingTests.Active_challenge_that_is_not_solved_does_not_unlock_the_story |
| U05 | StoryUnlocking.cs | zaključana je i tačka bez izazova | uhvaćen | integracioni: TourExecutionsQueryTests.Active_tour_reveals_the_secrets_of_the_reached_key_points_only |
| W01 | TourWalking.cs | tačka se dostiže na 60 m | uhvaćen | jedinični: TourWalkingTests.Tourist_reaches_the_next_key_point_only_within_50_m_of_it(metersAway: |
| W02 | TourWalking.cs | zamenska tačka se ne koristi pri proveri pozicije | uhvaćen | jedinični: PathPlanningTests.Key_points_are_reached_in_the_order_of_the_plan_and_a_replaced_one_at_its_alternative |
| W03 | TourWalking.cs | tačka bez izazova dobija podatak o rešenosti | ne računa se (bez vidljive razlike) |  |
| D01 | DetailFinding.cs | detalj sa pogrešnom turom | ne računa se (bez vidljive razlike) |  |
| D02 | DetailFinding.cs | detalj koji ne pripada tački | uhvaćen | jedinični: DetailFindingTests.Detail_that_does_not_belong_to_the_key_point_of_the_tour_is_rejected |
| P01 | PathPlanning.cs | izostavlja se mesto druge ture | uhvaćen | jedinični: PathPlanningTests.Place_that_does_not_belong_to_the_tour_cannot_be_left_out_of_its_plan |
| P02 | PathPlanning.cs | ranije zatvoreno mesto se vraća u plan | uhvaćen | jedinični: PathPlanningTests.New_plan_keeps_the_reached_key_points_and_returns_no_reported_place |
| P03 | PathPlanning.cs | odbijena izmena autora ispada iz plana | uhvaćen | jedinični: PathPlanningTests.Place_whose_change_by_the_author_was_declined_stays_through_every_later_change_of_the_plan |
| P04 | PathPlanning.cs | plan se računa od početne pozicije | uhvaćen | jedinični: PathPlanningTests.Rest_of_the_plan_starts_at_the_last_recorded_position_at_that_moment |
| P05 | PathPlanning.cs | ne traži se 45 minuta boravka | uhvaćen | jedinični: TourPlanTests.Place_is_available_only_when_it_is_open_from_arrival_until_45_minutes_later(arrival: |
| P06 | PathPlanning.cs | upozorenje ne računa 45 minuta boravka | **neuhvaćen** |  |
| P07 | PathPlanning.cs | upozorenje nosi najstariju umesto najnovije prijave | **neuhvaćen** |  |
| P08 | PathPlanning.cs | zatvorena alternativa se predlaže | uhvaćen | jedinični: PathPlanningTests.New_plan_keeps_the_reached_key_points_and_returns_no_reported_place |
| P09 | PathPlanning.cs | dostignuta tačka zadržava planirano vreme dolaska | **neuhvaćen** |  |
| P10 | PathPlanning.cs | nema gornje granice trajanja puta | uhvaćen | jedinični: TourPlanTests.Tour_with_an_extreme_duration_and_a_distant_alternative_can_still_be_planned |
| P11 | PathPlanning.cs | prijavljeno mesto ostaje u planu | uhvaćen | jedinični: PathPlanningTests.Place_whose_change_by_the_author_was_declined_leaves_the_plan_when_the_tourist_reports_it |
| P12 | PathPlanning.cs | predlaže se zatvorena alternativa po rasporedu | uhvaćen | jedinični: PathPlanningTests.Session_without_places_left_is_completed_only_when_a_key_point_was_reached(reachedCount: |
| G01 | PlaceReport.cs | turista se upozorava na sopstvenu prijavu | uhvaćen | jedinični: PathPlanningTests.Tourist_is_not_warned_about_their_own_report |
| G02 | PlaceReport.cs | prijava važi i narednog dana | uhvaćen | jedinični: PathPlanningTests.Tourist_is_warned_about_a_change_by_the_author_and_a_report_of_that_day_until_they_decline_it(isClosedByAuthor: |
| T01 | TourExecutionsService.cs | izostavlja se mesto koje niko nije prijavio | uhvaćen | integracioni: TourExecutionsCommandTests.Omitted_place_that_nobody_reported_stays_in_the_plan |
| T02 | TourExecutionsService.cs | izostavlja se mesto po sopstvenoj ili jučerašnjoj prijavi | **neuhvaćen** |  |
| T03 | TourExecutionsService.cs | odgovor na prijavu pre polaska se zaboravlja | uhvaćen | integracioni: TourExecutionsCommandTests.Report_the_tourist_decided_to_ignore_before_setting_out_is_remembered_as_declined |
| T04 | TourExecutionsService.cs | pamti se i upozorenje na koje turista nije odgovorio | **neuhvaćen** |  |
| T05 | TourExecutionsService.cs | pokretanje ne pita modul Payment | **neuhvaćen** |  |
| T06 | TourExecutionsService.cs | nastavak ne pita modul Payment | **neuhvaćen** |  |
| T07 | TourExecutionsService.cs | rešen izazov se ne beleži pri dolasku | **neuhvaćen** |  |
| T08 | TourExecutionsService.cs | neaktivan izazov se tretira kao aktivan | uhvaćen | integracioni: TourExecutionsCommandTests.Tourist_unlocks_the_story_of_a_key_point_whose_challenge_is_no_longer_active_and_it_is_stored_as_unlocked_without_solving |
| T09 | TourExecutionsService.cs | otključavanje ne pita modul Games da li je rešeno | uhvaćen | integracioni: TourExecutionsCommandTests.Tourist_cannot_unlock_the_story_of_a_key_point_whose_challenge_is_not_solved_and_nothing_is_unlocked |
| N01 | TourReplanningService.cs | autor se obaveštava o svakoj prijavi | uhvaćen | integracioni: TourReplanningCommandTests.Second_report_of_a_place_on_the_same_day_is_stored_without_another_notification |
| N02 | TourReplanningService.cs | autor se nikad ne obaveštava | uhvaćen | integracioni: TourReplanningCommandTests.Report_changes_only_the_reporters_session_and_the_first_one_of_the_day_notifies_the_author |
| N03 | TourReplanningService.cs | prijava jednog mesta guši obaveštenje o drugom | uhvaćen | integracioni: TourReplanningCommandTests.Report_changes_only_the_reporters_session_and_the_first_one_of_the_day_notifies_the_author |
| N04 | TourReplanningService.cs | jučerašnja prijava guši današnje obaveštenje | **neuhvaćen** |  |
| N05 | TourReplanningService.cs | prihvataju se i upozorenja koja turista nije prihvatio | **neuhvaćen** |  |
| N06 | TourReplanningService.cs | izmena autora trajno zatvara mesto za turistu | **neuhvaćen** |  |
| N07 | TourReplanningService.cs | odbijaju se i upozorenja koja turista nije odbio | **neuhvaćen** |  |
| Q01 | TourExecutionRepository.cs | pristup tuđoj izvedbi | uhvaćen | integracioni: TourExecutionsQueryTests.Tourist_cannot_read_another_tourists_session |
| Q02 | TourExecutionRepository.cs | uzima se tura u toku drugog turiste | uhvaćen | integracioni: TourExecutionsQueryTests.Tourist_without_a_tour_in_progress_gets_no_active_tour |
| Q03 | TourExecutionReadRepository.cs | prihvaćena izmena se računa kao nova prijava | uhvaćen | integracioni: AvailabilityAuthoringQueryTests.Author_sees_how_many_times_a_place_was_reported_as_closed_and_when_it_was_last |
| Q04 | TourExecutionReadRepository.cs | učitavaju se prijave drugih tura | ne računa se (bez vidljive razlike) |  |
