Feature: Links

  Scenario Outline: The start page has no link that this feature does not check
    Given I open the page "/?lang=<language>"
    Then the page has only these links:
      | address                                     |
      | https://www.mustangproject.org/commandline/ |
      | https://github.com/ZUGFeRD/corpus           |
      | api/docs/swagger                            |
      | api/docs/redoc                              |
      | https://mustangproject.org/                 |
      | https://www.mustangproject.org/commandline/ |
      | https://github.com/ZUGFeRD/mustangproject   |
      | https://lovable.dev/                        |

    # title-format: Language <language>
    Examples:
      | language |
      | en       |
      | de       |

  Scenario Outline: A link opens the API documentation
    Given I am on the start page
    Then the link "<link>" opens "<path>" in a new tab with the text "Validates a ZuGFeRD PDF file"

    # title-format: <link>
    Examples:
      | link       | path              |
      | Swagger UI | /api/docs/swagger |
      | ReDoc      | /api/docs/redoc   |

  Scenario Outline: A link opens a website
    Given I am on the start page
    Then the link "<link>" opens the website "<address>" in a new tab

    # title-format: <link>
    Examples:
      | link                                        | address                                     |
      | Mustang-Project CLI                         | https://www.mustangproject.org/commandline/ |
      | View Sample Files on GitHub                 | https://github.com/ZUGFeRD/corpus           |
      | https://mustangproject.org/                 | https://mustangproject.org/                 |
      | https://www.mustangproject.org/commandline/ | https://www.mustangproject.org/commandline/ |
      | https://github.com/ZUGFeRD/mustangproject   | https://github.com/ZUGFeRD/mustangproject   |
      | Lovable platform                            | https://lovable.dev/                        |

  Scenario Outline: A German link opens a website
    Given I open the page "/?lang=de"
    Then the link "<link>" opens the website "<address>" in a new tab

    # title-format: <link>
    Examples:
      | link                               | address                                     |
      | Mustang-CLI                        | https://www.mustangproject.org/commandline/ |
      | Beispieldateien auf GitHub ansehen | https://github.com/ZUGFeRD/corpus           |
      | Lovable                            | https://lovable.dev/                        |

  # https://lovable.dev/ is not in this list, because it rejects requests from scripts with the status 403.
  @external
  Scenario Outline: The website of a link exists
    Then the website "<address>" exists

    # title-format: <address>
    Examples:
      | address                                     |
      | https://www.mustangproject.org/commandline/ |
      | https://github.com/ZUGFeRD/corpus           |
      | https://mustangproject.org/                 |
      | https://github.com/ZUGFeRD/mustangproject   |
