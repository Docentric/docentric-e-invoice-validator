Feature: Language of the web UI

  Scenario: The query parameter selects German
    Given I open the page "/?lang=de"
    Then the page language is "de"
    And I see the heading "E-Rechnungen im Format ZUGFeRD, Factur-X oder UBL prüfen"
    And the run button shows "PDF validieren"

  Scenario: The language switch selects German and keeps it after a reload
    Given I am on the start page
    Then the page language is "en"
    When I select the language "Deutsch"
    Then the page language is "de"
    And the run button shows "PDF validieren"
    When I reload the page
    Then the page language is "de"
    And the run button shows "PDF validieren"

  Scenario: Toast and result in German
    Given I open the page "/?lang=de"
    When I select the operation "Validate XML"
    And I upload "samples/factur-x e-invoice.xml" and run the operation
    Then I see a success toast with the title "XML-Validierung" and the text "factur-x e-invoice.xml ({size}) ist gültig. Verarbeitet in {duration}"
    And the result status is "gültig"
    And the result section "Validierungsbericht" shows the "validationReport" from the API
