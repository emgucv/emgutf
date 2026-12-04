# --------------------------------------------------------
#  Copyright (C) 2004-2026 by EMGU Corporation. All rights reserved.
# --------------------------------------------------------

IF(HAVE_OSX)
  INSTALL(
    DIRECTORY ${CMAKE_CURRENT_SOURCE_DIR}
    DESTINATION Emgu.TF.Runtime/Maui/Mac
    COMPONENT emgutf_source
    FILES_MATCHING
    PATTERN "*.cs"
    PATTERN "Directory.Build.props"
    PATTERN "Emgu.TF.runtime.maui.macos.csproj"
    PATTERN ".svn" EXCLUDE
    PATTERN "obj" EXCLUDE
    PATTERN "CMakeFiles" EXCLUDE
    PATTERN "Emgu.TF.runtime.maui.macos.dir" EXCLUDE
    )

  IF(APPLE)
    PROJECT(Emgu.TF.runtime.maui.macos)
    SET(EXTRA_BUILD_FLAGS "/p:Platform=\"AnyCPU\"")

    BUILD_DOTNET_PROJ(${PROJECT_NAME} "${CMAKE_CURRENT_SOURCE_DIR}/${PROJECT_NAME}.csproj" "${EXTRA_BUILD_FLAGS}" ALL)

    ADD_DEPENDENCIES(${PROJECT_NAME} Emgu.TF)

    INSTALL(
      DIRECTORY
      ${CMAKE_CURRENT_SOURCE_DIR}/../../../libs/Build/${PROJECT_NAME}
      DESTINATION ${CPACK_PACKAGE_CLI_FOLDER}/Build
      COMPONENT emgutf_binary
      FILES_MATCHING
          PATTERN "*.dll"
          PATTERN "*.pdb"
          PATTERN "*.xml")
  ENDIF()
ENDIF()
