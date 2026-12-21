Feature: Server status

  Scenario: Java and Mustang CLI are available
    Given I am on the start page
    Then the server status shows Java and Mustang CLI with the versions from the health API

  Scenario: Java and Mustang CLI are not available
    Given the health API returns that Java and Mustang CLI are not present
    And I am on the start page
    Then the server status shows "Not available" for Java and Mustang CLI

  Scenario: The health request fails
    Given the API "/api/health" cannot be reached
    And I am on the start page
    Then the server status shows "Not available" for Java and Mustang CLI
    And the web UI writes the health error to the browser console
