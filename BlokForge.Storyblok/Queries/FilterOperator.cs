namespace BlokForge.Storyblok.Queries;

public enum FilterOperator
{
    Is,
    In,
    NotIn,
    Like,
    NotLike,
    AnyInArray,
    AllInArray,
    GreaterThanDate,
    LessThanDate,
    GreaterThanInteger,
    LessThanInteger,
    GreaterThanFloat,
    LessThanFloat
}